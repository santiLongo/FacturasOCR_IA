namespace FacturaExtractor.Application.Modelos;

public static class CodigoAutorizacion
{
    private const int CantidadDigitos = 14;

    public static bool TieneFormatoValido(string? codigo)
    {
        var tieneLargoCorrecto = codigo is not null && codigo.Length == CantidadDigitos;
        if (!tieneLargoCorrecto)
        {
            return false;
        }

        var sonTodosDigitos = codigo!.All(char.IsAsciiDigit);
        return sonTodosDigitos;
    }
}
