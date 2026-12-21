using System.Globalization;
using FacturaExtractor.Application.Modelos;

namespace FacturaExtractor.Application.Servicios;

public class ValidarFacturaService
{
    private const decimal ToleranciaImportes = 0.05m;
    private const string NoSePudoLeer = "No se pudo leer";
    private static readonly int[] TiposDocConCuit = { 80, 86 };

    private readonly ValidarCuitService _validarCuitService;
    private readonly TimeProvider _timeProvider;

    public ValidarFacturaService(ValidarCuitService validarCuitService, TimeProvider timeProvider)
    {
        _validarCuitService = validarCuitService;
        _timeProvider = timeProvider;
    }

    public ResultadoValidacion Validar(FacturaData data, LecturaFactura lecturaRegex, LecturaFactura? lecturaIa)
    {
        var errors = new Dictionary<string, string>();
        var warnings = new Dictionary<string, string>();

        AgregarErroresDeObligatorios(data, errors);
        AgregarErroresDeFormato(data, errors);

        AgregarWarningDeSumaDeImportes(data, warnings);
        AgregarWarningDeVencimiento(data, warnings);
        AgregarWarningDeLetra(data, lecturaRegex, lecturaIa, warnings);
        AgregarWarningDeReceptorIgualAlEmisor(data, warnings);
        AgregarWarningDeFechaFutura(data, warnings);

        foreach (var claveConError in errors.Keys)
        {
            warnings.Remove(claveConError);
        }

        var resultado = new ResultadoValidacion(errors, warnings);
        return resultado;
    }

    private static void AgregarErroresDeObligatorios(FacturaData data, Dictionary<string, string> errors)
    {
        var obligatorios = new (string Clave, object? Valor)[]
        {
            ("tipoComprobante", data.TipoComprobante),
            ("letra", data.Letra),
            ("puntoVenta", data.PuntoVenta),
            ("numero", data.Numero),
            ("fechaEmision", data.FechaEmision),
            ("emisorCuit", data.EmisorCuit),
            ("receptorTipoDoc", data.ReceptorTipoDoc),
            ("receptorNroDoc", data.ReceptorNroDoc),
            ("total", data.Total),
            ("autorizacionTipo", data.AutorizacionTipo),
            ("autorizacionCodigo", data.AutorizacionCodigo)
        };

        foreach (var (clave, valor) in obligatorios)
        {
            var esTextoVacio = valor is string texto && texto.Length == 0;
            var falta = valor is null || esTextoVacio;
            if (falta)
            {
                errors[clave] = NoSePudoLeer;
            }
        }
    }

    private void AgregarErroresDeFormato(FacturaData data, Dictionary<string, string> errors)
    {
        var tieneEmisorCuit = !string.IsNullOrEmpty(data.EmisorCuit);
        var emisorCuitValido = _validarCuitService.EsValido(data.EmisorCuit);
        if (tieneEmisorCuit && !emisorCuitValido)
        {
            errors["emisorCuit"] = $"CUIT inválido (dígito verificador): {data.EmisorCuit}";
        }

        var tieneReceptorDoc = !string.IsNullOrEmpty(data.ReceptorNroDoc);
        var receptorEsCuit = data.ReceptorTipoDoc is not null && TiposDocConCuit.Contains(data.ReceptorTipoDoc.Value);
        var receptorCuitValido = _validarCuitService.EsValido(data.ReceptorNroDoc);
        if (tieneReceptorDoc && receptorEsCuit && !receptorCuitValido)
        {
            errors["receptorNroDoc"] = $"CUIT inválido (dígito verificador): {data.ReceptorNroDoc}";
        }

        var tieneCodigoAutorizacion = !string.IsNullOrEmpty(data.AutorizacionCodigo);
        var codigoTiene14Digitos = CodigoAutorizacion.TieneFormatoValido(data.AutorizacionCodigo);
        if (tieneCodigoAutorizacion && !codigoTiene14Digitos)
        {
            errors["autorizacionCodigo"] = $"Debe tener 14 dígitos: {data.AutorizacionCodigo}";
        }

        var totalInvalido = data.Total is not null && data.Total <= 0;
        if (totalInvalido)
        {
            var totalFormateado = data.Total!.Value.ToString(CultureInfo.InvariantCulture);
            errors["total"] = $"Total inválido: {totalFormateado}";
        }

        var tipoDesconocido = data.TipoComprobante is not null && !TiposComprobante.Existe(data.TipoComprobante);
        if (tipoDesconocido)
        {
            errors["tipoComprobante"] = $"Código de comprobante desconocido: {data.TipoComprobante}";
        }
    }

    private static void AgregarWarningDeSumaDeImportes(FacturaData data, Dictionary<string, string> warnings)
    {
        var importes = new[]
        {
            data.NetoGravado,
            data.NoGravado,
            data.Exento,
            data.IvaTotal,
            data.PercepcionIva,
            data.PercepcionIibb,
            data.OtrosTributos
        };
        var suma = importes.Sum(ValorOCero);

        var hayParaComparar = data.Total is not null && suma > 0;
        if (!hayParaComparar)
        {
            return;
        }

        var diferencia = Math.Abs(suma - data.Total!.Value);
        var noCuadra = diferencia > ToleranciaImportes;
        if (!noCuadra)
        {
            return;
        }

        var sumaFormateada = suma.ToString("F2", CultureInfo.InvariantCulture);
        var totalFormateado = data.Total.Value.ToString("F2", CultureInfo.InvariantCulture);
        warnings["total"] = $"No cuadra: suma de importes {sumaFormateada} vs total {totalFormateado}";
    }

    private static void AgregarWarningDeVencimiento(FacturaData data, Dictionary<string, string> warnings)
    {
        var vencidoAlEmitir = data.AutorizacionVencimiento is not null
            && data.FechaEmision is not null
            && data.AutorizacionVencimiento < data.FechaEmision;
        if (!vencidoAlEmitir)
        {
            return;
        }

        var tipoAutorizacion = string.IsNullOrEmpty(data.AutorizacionTipo) ? "Autorización" : data.AutorizacionTipo;
        var vencimiento = FormatearFecha(data.AutorizacionVencimiento!.Value);
        var emision = FormatearFecha(data.FechaEmision!.Value);
        warnings["autorizacionVencimiento"] = $"{tipoAutorizacion} vencido al emitir ({vencimiento} < {emision})";
    }

    private static void AgregarWarningDeLetra(FacturaData data, LecturaFactura lecturaRegex, LecturaFactura? lecturaIa, Dictionary<string, string> warnings)
    {
        var letraLeida = string.IsNullOrEmpty(lecturaRegex.Letra) ? lecturaIa?.Letra : lecturaRegex.Letra;
        var letraDelTipo = TiposComprobante.LetraDe(data.TipoComprobante);
        var hayQueComparar = letraDelTipo is not null && !string.IsNullOrEmpty(letraLeida);
        if (!hayQueComparar)
        {
            return;
        }

        var letrasDistintas = letraDelTipo != letraLeida;
        if (letrasDistintas)
        {
            warnings["letra"] = $"La letra impresa ({letraLeida}) no coincide con el tipo {data.TipoComprobante} ({letraDelTipo})";
        }
    }

    private static void AgregarWarningDeReceptorIgualAlEmisor(FacturaData data, Dictionary<string, string> warnings)
    {
        var receptorIgualAlEmisor = !string.IsNullOrEmpty(data.EmisorCuit) && data.EmisorCuit == data.ReceptorNroDoc;
        if (receptorIgualAlEmisor)
        {
            warnings["receptorNroDoc"] = "Es igual al CUIT del emisor";
        }
    }

    private void AgregarWarningDeFechaFutura(FacturaData data, Dictionary<string, string> warnings)
    {
        var ahora = _timeProvider.GetLocalNow();
        var hoy = DateOnly.FromDateTime(ahora.DateTime);
        var esFutura = data.FechaEmision is not null && data.FechaEmision > hoy;
        if (esFutura)
        {
            var fechaFormateada = FormatearFecha(data.FechaEmision!.Value);
            warnings["fechaEmision"] = $"Fecha futura: {fechaFormateada}";
        }
    }


    private static decimal ValorOCero(decimal? importe)
    {
        return importe ?? 0m;
    }

    private static string FormatearFecha(DateOnly fecha)
    {
        var fechaIso = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return fechaIso;
    }
}
