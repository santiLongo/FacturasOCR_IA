using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Application.LeerConRegex;

public class LeerAutorizacionService
{
    private const int CaracteresParaBuscarVencimiento = 160;

    private readonly ParsearFechaService _parsearFechaService;

    public LeerAutorizacionService(ParsearFechaService parsearFechaService)
    {
        _parsearFechaService = parsearFechaService;
    }

    public LecturaAutorizacion Leer(string texto)
    {
        var textoNormalizado = PatronesFactura.NormalizarSaltosDeLinea(texto);

        string? tipo = null;
        string? codigo = null;
        DateOnly? vencimiento = null;

        var coincidencia = PatronesFactura.Autorizacion.Match(textoNormalizado);
        if (coincidencia.Success)
        {
            var etiqueta = coincidencia.Groups[1].Value;
            var etiquetaLimpia = PatronesFactura.NoAlfanumerico.Replace(etiqueta, string.Empty);
            tipo = etiquetaLimpia.ToUpperInvariant();
            codigo = coincidencia.Groups[2].Value;
            vencimiento = LeerVencimientoDespuesDelCodigo(textoNormalizado, coincidencia.Index + coincidencia.Length);
        }

        if (vencimiento is null)
        {
            var vencimientoConEtiqueta = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.VencimientoAutorizacionConEtiqueta, textoNormalizado);
            vencimiento = _parsearFechaService.Parsear(vencimientoConEtiqueta);
        }

        var lectura = new LecturaAutorizacion(tipo, codigo, vencimiento);
        return lectura;
    }

    private DateOnly? LeerVencimientoDespuesDelCodigo(string texto, int finDelCodigo)
    {
        var caracteresDisponibles = Math.Min(CaracteresParaBuscarVencimiento, texto.Length - finDelCodigo);
        var textoSiguiente = texto.Substring(finDelCodigo, caracteresDisponibles);
        var primeraFecha = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.CualquierFecha, textoSiguiente);
        var vencimiento = _parsearFechaService.Parsear(primeraFecha);
        return vencimiento;
    }
}
