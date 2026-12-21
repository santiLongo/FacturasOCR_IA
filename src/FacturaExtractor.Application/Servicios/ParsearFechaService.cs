using System.Globalization;

namespace FacturaExtractor.Application.Servicios;

public class ParsearFechaService
{
    private static readonly string[] Formatos =
    {
        "d/M/yyyy",
        "d-M-yyyy",
        "yyyy-M-d",
        "yyyyMMdd",
        "d/M/yy",
        "d-M-yy"
    };

    private static readonly CultureInfo Cultura = CrearCultura();

    public DateOnly? Parsear(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        var textoLimpio = texto.Trim();
        var pudoParsear = DateOnly.TryParseExact(textoLimpio, Formatos, Cultura, DateTimeStyles.None, out var fecha);
        if (!pudoParsear)
        {
            return null;
        }

        var anioValido = fecha.Year >= 2000 && fecha.Year <= 2100;
        if (!anioValido)
        {
            return null;
        }

        return fecha;
    }

    // Años de 2 dígitos con el criterio POSIX: 00-68 -> 20xx, 69-99 -> 19xx.
    private static CultureInfo CrearCultura()
    {
        var cultura = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        cultura.DateTimeFormat.Calendar.TwoDigitYearMax = 2068;
        return cultura;
    }
}
