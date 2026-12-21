namespace FacturaExtractor.Application.Modelos;

public static class TiposComprobante
{
    public const string Factura = "Factura";
    public const string NotaDeCredito = "Nota de Crédito";
    public const string NotaDeDebito = "Nota de Débito";
    public const string Recibo = "Recibo";
    public const string FacturaDeCreditoMiPyme = "Factura de Crédito MiPyME";

    private static readonly Dictionary<int, (string Descripcion, string Letra)> Catalogo = new()
    {
        [1] = (Factura, "A"),
        [2] = (NotaDeDebito, "A"),
        [3] = (NotaDeCredito, "A"),
        [4] = (Recibo, "A"),
        [6] = (Factura, "B"),
        [7] = (NotaDeDebito, "B"),
        [8] = (NotaDeCredito, "B"),
        [9] = (Recibo, "B"),
        [11] = (Factura, "C"),
        [12] = (NotaDeDebito, "C"),
        [13] = (NotaDeCredito, "C"),
        [15] = (Recibo, "C"),
        [19] = (Factura, "E"),
        [20] = (NotaDeDebito, "E"),
        [21] = (NotaDeCredito, "E"),
        [51] = (Factura, "M"),
        [52] = (NotaDeDebito, "M"),
        [53] = (NotaDeCredito, "M"),
        [201] = (FacturaDeCreditoMiPyme, "A"),
        [202] = ("Nota de Débito MiPyME", "A"),
        [203] = ("Nota de Crédito MiPyME", "A"),
        [206] = (FacturaDeCreditoMiPyme, "B"),
        [207] = ("Nota de Débito MiPyME", "B"),
        [208] = ("Nota de Crédito MiPyME", "B"),
        [211] = (FacturaDeCreditoMiPyme, "C"),
        [212] = ("Nota de Débito MiPyME", "C"),
        [213] = ("Nota de Crédito MiPyME", "C"),
    };

    public static bool Existe(int? codigo)
    {
        if (codigo is null)
        {
            return false;
        }

        var existe = Catalogo.ContainsKey(codigo.Value);
        return existe;
    }

    public static string? DescripcionDe(int? codigo)
    {
        var existe = Existe(codigo);
        if (!existe)
        {
            return null;
        }

        var descripcion = Catalogo[codigo!.Value].Descripcion;
        return descripcion;
    }

    public static string? LetraDe(int? codigo)
    {
        var existe = Existe(codigo);
        if (!existe)
        {
            return null;
        }

        var letra = Catalogo[codigo!.Value].Letra;
        return letra;
    }

    public static int? BuscarCodigo(string tipoTexto, string letra)
    {
        foreach (var (codigo, tipo) in Catalogo)
        {
            var mismaDescripcion = string.Equals(tipo.Descripcion, tipoTexto, StringComparison.OrdinalIgnoreCase);
            var mismaLetra = tipo.Letra == letra;
            if (mismaDescripcion && mismaLetra)
            {
                return codigo;
            }
        }

        return null;
    }

    // Lleva el texto libre ("NOTA DE CREDITO", "Factura de Crédito Electrónica MiPyMEs") a una descripción del catálogo.
    public static string? NormalizarTipoTexto(string? texto)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return null;
        }

        var minusculas = texto.ToLowerInvariant();
        var esMiPyme = minusculas.Contains("mipyme");
        if (esMiPyme)
        {
            // Las notas MiPyME no se mapean y "credito" sin tilde tampoco: se mantiene el comportamiento de la versión original.
            var esFacturaDeCredito = minusculas.Contains("crédito") && !minusculas.Contains("nota");
            if (esFacturaDeCredito)
            {
                return FacturaDeCreditoMiPyme;
            }

            return null;
        }

        var esCredito = minusculas.Contains("crédito") || minusculas.Contains("credito");
        if (esCredito)
        {
            return NotaDeCredito;
        }

        var esDebito = minusculas.Contains("débito") || minusculas.Contains("debito");
        if (esDebito)
        {
            return NotaDeDebito;
        }

        var esRecibo = minusculas.Contains("recibo");
        if (esRecibo)
        {
            return Recibo;
        }

        var esFactura = minusculas.Contains("factura");
        if (esFactura)
        {
            return Factura;
        }

        return null;
    }
}
