using System.Globalization;
using System.Text.RegularExpressions;

namespace FacturaExtractor.Application.Servicios;

public partial class ParsearImporteService
{
    public decimal? Parsear(string? texto)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return null;
        }

        var limpio = CaracteresNoNumericos().Replace(texto, string.Empty);
        var normalizado = NormalizarSeparadores(limpio);

        var estilos = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        var pudoParsear = decimal.TryParse(normalizado, estilos, CultureInfo.InvariantCulture, out var importe);
        if (!pudoParsear)
        {
            return null;
        }

        var redondeado = Math.Round(importe, 2);
        return redondeado;
    }

    // El separador decimal es el que aparece último: "1.234,56" -> coma, "1,234.56" -> punto.
    private static string NormalizarSeparadores(string texto)
    {
        var tieneComa = texto.Contains(',');
        var tienePunto = texto.Contains('.');

        if (tieneComa && tienePunto)
        {
            var comaEsDecimal = texto.LastIndexOf(',') > texto.LastIndexOf('.');
            if (comaEsDecimal)
            {
                var sinMiles = texto.Replace(".", string.Empty);
                var conPuntoDecimal = sinMiles.Replace(",", ".");
                return conPuntoDecimal;
            }

            var sinComas = texto.Replace(",", string.Empty);
            return sinComas;
        }

        if (tieneComa)
        {
            var sinPuntos = texto.Replace(".", string.Empty);
            var conPuntoDecimal = sinPuntos.Replace(",", ".");
            return conPuntoDecimal;
        }

        return texto;
    }

    [GeneratedRegex(@"[^\d,.\-]")]
    private static partial Regex CaracteresNoNumericos();
}
