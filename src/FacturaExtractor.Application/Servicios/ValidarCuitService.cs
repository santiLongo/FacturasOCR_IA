using System.Text.RegularExpressions;

namespace FacturaExtractor.Application.Servicios;

public partial class ValidarCuitService
{
    private static readonly int[] Pesos = { 5, 4, 3, 2, 7, 6, 5, 4, 3, 2 };

    public bool EsValido(string? cuit)
    {
        var textoCuit = cuit ?? string.Empty;
        var digitos = NoDigitos().Replace(textoCuit, string.Empty);
        if (digitos.Length != 11)
        {
            return false;
        }

        var suma = 0;
        for (var i = 0; i < Pesos.Length; i++)
        {
            var digito = digitos[i] - '0';
            suma += digito * Pesos[i];
        }

        var digitoCalculado = 11 - suma % 11;
        if (digitoCalculado == 11)
        {
            digitoCalculado = 0;
        }
        else if (digitoCalculado == 10)
        {
            digitoCalculado = 9;
        }

        var digitoVerificador = digitos[10] - '0';
        var esValido = digitoCalculado == digitoVerificador;
        return esValido;
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex NoDigitos();
}
