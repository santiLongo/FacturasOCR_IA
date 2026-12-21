using System.Globalization;
using System.Text.RegularExpressions;
using FacturaExtractor.Application.Modelos;
using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Application.LeerConRegex;

public class LeerImportesService
{
    private readonly ParsearImporteService _parsearImporteService;

    public LeerImportesService(ParsearImporteService parsearImporteService)
    {
        _parsearImporteService = parsearImporteService;
    }

    public LecturaImportes Leer(string texto)
    {
        var textoNormalizado = PatronesFactura.NormalizarSaltosDeLinea(texto);

        var netoGravado = LeerImporte(PatronesFactura.NetoGravado, textoNormalizado);
        var noGravado = LeerImporte(PatronesFactura.NoGravado, textoNormalizado);
        var exento = LeerImporte(PatronesFactura.Exento, textoNormalizado);
        var percepcionIva = LeerImporte(PatronesFactura.PercepcionIva, textoNormalizado);
        var percepcionIibb = LeerImporte(PatronesFactura.PercepcionIibb, textoNormalizado);
        var otrosTributos = LeerImporte(PatronesFactura.OtrosTributos, textoNormalizado);
        var iva = LeerAlicuotasIva(textoNormalizado);
        var total = LeerTotal(textoNormalizado);

        var lectura = new LecturaImportes(
            netoGravado,
            noGravado,
            exento,
            iva,
            percepcionIva,
            percepcionIibb,
            otrosTributos,
            total);
        return lectura;
    }

    private decimal? LeerImporte(Regex patron, string texto)
    {
        var importeLeido = PatronesFactura.BuscarPrimerGrupo(patron, texto);
        var importe = _parsearImporteService.Parsear(importeLeido);
        return importe;
    }

    // Las alícuotas que aparecen sin importe (o con importe 0) se ignoran.
    private List<AlicuotaIva> LeerAlicuotasIva(string texto)
    {
        var alicuotas = new List<AlicuotaIva>();
        var coincidencias = PatronesFactura.AlicuotaIva.Matches(texto);
        foreach (Match coincidencia in coincidencias)
        {
            var importe = _parsearImporteService.Parsear(coincidencia.Groups[2].Value);
            var tieneImporte = importe is not null && importe != 0;
            if (!tieneImporte)
            {
                continue;
            }

            var alicuotaConPunto = coincidencia.Groups[1].Value.Replace(",", ".");
            var alicuota = decimal.Parse(alicuotaConPunto, CultureInfo.InvariantCulture);
            alicuotas.Add(new AlicuotaIva(alicuota, importe!.Value));
        }

        return alicuotas;
    }

    // Se toma la última coincidencia: el total final suele estar al pie, después de subtotales.
    private decimal? LeerTotal(string texto)
    {
        var coincidencias = PatronesFactura.Total.Matches(texto);
        if (coincidencias.Count == 0)
        {
            return null;
        }

        var ultimaCoincidencia = coincidencias[coincidencias.Count - 1];
        var total = _parsearImporteService.Parsear(ultimaCoincidencia.Groups[1].Value);
        return total;
    }
}
