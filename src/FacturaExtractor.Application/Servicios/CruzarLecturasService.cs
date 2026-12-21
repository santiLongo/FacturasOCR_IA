using System.Globalization;
using FacturaExtractor.Application.Modelos;

namespace FacturaExtractor.Application.Servicios;

public class CruzarLecturasService
{
    private const decimal ToleranciaImportes = 0.05m;
    private const string MonedaPorDefecto = "PES";

    private readonly ValidarCuitService _validarCuitService;

    public CruzarLecturasService(ValidarCuitService validarCuitService)
    {
        _validarCuitService = validarCuitService;
    }

    public ResultadoCruce Cruzar(LecturaFactura lecturaRegex, LecturaFactura? lecturaIa)
    {
        var regex = lecturaRegex;
        var ia = lecturaIa ?? new LecturaFactura();
        var warnings = new Dictionary<string, string>();

        var tipoComprobante = ResolverValor("tipoComprobante", regex.TipoComprobante, ia.TipoComprobante, SonIguales, TiposComprobante.Existe, warnings);
        var puntoVenta = ResolverValor("puntoVenta", regex.PuntoVenta, ia.PuntoVenta, SonIguales, SiempreValido, warnings);
        var numero = ResolverValor("numero", regex.Numero, ia.Numero, SonIguales, SiempreValido, warnings);
        var fechaEmision = ResolverValor("fechaEmision", regex.FechaEmision, ia.FechaEmision, SonIguales, SiempreValido, warnings);
        var emisorCuit = ResolverTexto("emisorCuit", regex.EmisorCuit, ia.EmisorCuit, _validarCuitService.EsValido, warnings);
        var receptorNroDoc = ResolverTexto("receptorNroDoc", regex.ReceptorNroDoc, ia.ReceptorNroDoc, SiempreValido, warnings);
        var total = ResolverValor("total", regex.Total, ia.Total, SonImportesIguales, EsTotalValido, warnings);
        var autorizacionTipo = ResolverTexto("autorizacionTipo", regex.AutorizacionTipo, ia.AutorizacionTipo, SiempreValido, warnings);
        var autorizacionCodigo = ResolverTexto("autorizacionCodigo", regex.AutorizacionCodigo, ia.AutorizacionCodigo, CodigoAutorizacion.TieneFormatoValido, warnings);

        var (letra, tipoComprobanteDesc) = ArmarLetraYDescripcion(tipoComprobante, regex, ia);
        var numeroFormateado = FormatearNumero(puntoVenta, numero);
        var iva = regex.Iva ?? new List<AlicuotaIva>();
        var ivaTotal = CalcularIvaTotal(iva, ia.IvaTotal);
        var monedaLeida = PrimerTextoConValor(regex.Moneda, ia.Moneda);
        var moneda = monedaLeida ?? MonedaPorDefecto;

        var data = new FacturaData
        {
            TipoComprobante = tipoComprobante,
            TipoComprobanteDesc = tipoComprobanteDesc,
            Letra = letra,
            PuntoVenta = puntoVenta,
            Numero = numero,
            NumeroFormateado = numeroFormateado,
            FechaEmision = fechaEmision,
            Moneda = moneda,
            CondicionVenta = regex.CondicionVenta,

            EmisorCuit = emisorCuit,
            EmisorRazonSocial = ia.EmisorRazonSocial,
            EmisorCondicionIva = ia.EmisorCondicionIva,

            ReceptorTipoDoc = regex.ReceptorTipoDoc ?? ia.ReceptorTipoDoc,
            ReceptorNroDoc = receptorNroDoc,
            ReceptorRazonSocial = PrimerTextoConValor(regex.ReceptorRazonSocial, ia.ReceptorRazonSocial),
            ReceptorCondicionIva = ia.ReceptorCondicionIva,

            NetoGravado = regex.NetoGravado ?? ia.NetoGravado,
            NoGravado = regex.NoGravado,
            Exento = regex.Exento,
            Iva = iva,
            IvaTotal = ivaTotal,
            PercepcionIva = regex.PercepcionIva,
            PercepcionIibb = regex.PercepcionIibb,
            OtrosTributos = regex.OtrosTributos,
            Total = total,

            AutorizacionTipo = autorizacionTipo,
            AutorizacionCodigo = autorizacionCodigo,
            AutorizacionVencimiento = regex.AutorizacionVencimiento ?? ia.AutorizacionVencimiento
        };

        var resultado = new ResultadoCruce(data, warnings);
        return resultado;
    }

    private static T? ResolverValor<T>(
        string propiedad,
        T? valorTexto,
        T? valorIa,
        Func<T, T, bool> sonIguales,
        Func<T?, bool> esValido,
        Dictionary<string, string> warnings) where T : struct
    {
        if (valorTexto is null)
        {
            return valorIa;
        }

        if (valorIa is null)
        {
            return valorTexto;
        }

        var iguales = sonIguales(valorTexto.Value, valorIa.Value);
        if (iguales)
        {
            return valorTexto;
        }

        var textoEsValido = esValido(valorTexto);
        var iaEsValida = esValido(valorIa);
        var usarIa = ElegirEntreDistintos(propiedad, valorTexto.Value, valorIa.Value, textoEsValido, iaEsValida, warnings);
        if (usarIa)
        {
            return valorIa;
        }

        return valorTexto;
    }

    private static string? ResolverTexto(
        string propiedad,
        string? valorTexto,
        string? valorIa,
        Func<string?, bool> esValido,
        Dictionary<string, string> warnings)
    {
        if (valorTexto is null)
        {
            return valorIa;
        }

        if (valorIa is null)
        {
            return valorTexto;
        }

        var iguales = SonIguales(valorTexto, valorIa);
        if (iguales)
        {
            return valorTexto;
        }

        var textoEsValido = esValido(valorTexto);
        var iaEsValida = esValido(valorIa);
        var usarIa = ElegirEntreDistintos(propiedad, valorTexto, valorIa, textoEsValido, iaEsValida, warnings);
        if (usarIa)
        {
            return valorIa;
        }

        return valorTexto;
    }

    // Ante lecturas distintas gana el texto, salvo que el texto sea inválido y la IA no.
    private static bool ElegirEntreDistintos(
        string propiedad,
        object valorTexto,
        object valorIa,
        bool textoEsValido,
        bool iaEsValida,
        Dictionary<string, string> warnings)
    {
        var textoFormateado = Formatear(valorTexto);
        var iaFormateada = Formatear(valorIa);
        var usarIa = iaEsValida && !textoEsValido;
        if (usarIa)
        {
            warnings[propiedad] = $"Lecturas distintas: texto={textoFormateado}, IA={iaFormateada}. Se usó IA (el otro es inválido).";
            return true;
        }

        warnings[propiedad] = $"Lecturas distintas: texto={textoFormateado}, IA={iaFormateada}. Se usó texto.";
        return false;
    }

    private static (string? Letra, string? Descripcion) ArmarLetraYDescripcion(int? tipoComprobante, LecturaFactura regex, LecturaFactura ia)
    {
        var tipoConocido = TiposComprobante.Existe(tipoComprobante);

        string? letra;
        string? descripcionBase;
        if (tipoConocido)
        {
            letra = TiposComprobante.LetraDe(tipoComprobante);
            descripcionBase = TiposComprobante.DescripcionDe(tipoComprobante);
        }
        else
        {
            letra = PrimerTextoConValor(regex.Letra, ia.Letra);
            descripcionBase = PrimerTextoConValor(regex.TipoTexto, ia.TipoTexto);
        }

        var tieneDescripcionYLetra = descripcionBase is not null && letra is not null;
        if (tieneDescripcionYLetra)
        {
            var descripcionConLetra = $"{descripcionBase} {letra}";
            return (letra, descripcionConLetra);
        }

        return (letra, descripcionBase);
    }

    private static string? FormatearNumero(int? puntoVenta, int? numero)
    {
        var faltaAlguno = puntoVenta is null || numero is null;
        if (faltaAlguno)
        {
            return null;
        }

        var numeroFormateado = $"{puntoVenta:D5}-{numero:D8}";
        return numeroFormateado;
    }

    private static decimal? CalcularIvaTotal(List<AlicuotaIva> iva, decimal? ivaTotalIa)
    {
        if (iva.Count == 0)
        {
            return ivaTotalIa;
        }

        var suma = iva.Sum(ImporteDe);
        var sumaRedondeada = Math.Round(suma, 2);
        return sumaRedondeada;
    }

    private static decimal ImporteDe(AlicuotaIva alicuota)
    {
        return alicuota.Importe;
    }

    private static string? PrimerTextoConValor(string? valorTexto, string? valorIa)
    {
        var textoTieneValor = !string.IsNullOrEmpty(valorTexto);
        if (textoTieneValor)
        {
            return valorTexto;
        }

        return valorIa;
    }

    private static bool SonIguales<T>(T valorTexto, T valorIa) where T : struct
    {
        var iguales = valorTexto.Equals(valorIa);
        return iguales;
    }

    private static bool SonIguales(string valorTexto, string valorIa)
    {
        var textoLimpio = valorTexto.Trim();
        var iaLimpia = valorIa.Trim();
        var iguales = string.Equals(textoLimpio, iaLimpia, StringComparison.OrdinalIgnoreCase);
        return iguales;
    }

    private static bool SonImportesIguales(decimal valorTexto, decimal valorIa)
    {
        var diferencia = Math.Abs(valorTexto - valorIa);
        var iguales = diferencia <= ToleranciaImportes;
        return iguales;
    }

    private static bool SiempreValido<T>(T? valor)
    {
        return true;
    }

    private static bool EsTotalValido(decimal? total)
    {
        var esValido = total > 0;
        return esValido;
    }


    private static string Formatear(object valor)
    {
        if (valor is DateOnly fecha)
        {
            var fechaIso = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return fechaIso;
        }

        if (valor is IFormattable formateable)
        {
            var textoInvariante = formateable.ToString(null, CultureInfo.InvariantCulture);
            return textoInvariante;
        }

        var texto = valor.ToString() ?? string.Empty;
        return texto;
    }
}
