using System.Text.RegularExpressions;

namespace FacturaExtractor.Application.LeerConRegex;

public static partial class PatronesFactura
{
    private const RegexOptions Opciones = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    private const string Fecha = @"\d{1,2}[/-]\d{1,2}[/-]\d{2,4}";
    private const string Importe = @"-?\d{1,3}(?:\.\d{3})*,\d{2}|-?\d{1,3}(?:,\d{3})*\.\d{2}|-?\d+,\d{2}|-?\d+\.\d{2}";
    private const string ImporteDespuesDeEtiqueta = @"[^\n\d-]*(" + Importe + ")";

    public static string NormalizarSaltosDeLinea(string texto)
    {
        var normalizado = texto.Replace("\r", string.Empty);
        return normalizado;
    }

    public static string? BuscarPrimerGrupo(Regex regex, string texto)
    {
        var coincidencia = regex.Match(texto);
        if (!coincidencia.Success)
        {
            return null;
        }

        var valor = coincidencia.Groups[1].Value;
        return valor;
    }

    public static string? SoloDigitos(string? texto)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return null;
        }

        var digitos = NoDigito.Replace(texto, string.Empty);
        if (digitos.Length == 0)
        {
            return null;
        }

        return digitos;
    }

    public static int? ConvertirAEntero(string? texto)
    {
        var digitos = SoloDigitos(texto);
        if (digitos is null)
        {
            return null;
        }

        var pudoConvertir = int.TryParse(digitos, out var numero);
        if (!pudoConvertir)
        {
            return null;
        }

        return numero;
    }

    // ---------------------------------------------------------------- autorización

    // El separador entre "N" y el código es tolerante porque el OCR lee "Nº" como "N0%".
    [GeneratedRegex(@"\b(C\.?\s?A\.?\s?E\.?\s?A|C\.?\s?A\.?\s?E|C\.?\s?A\.?\s?I)\b\.?(?:\s*N[^\n]{0,4}?)?[\s:.\-]*(\d{14})\b", Opciones)]
    private static partial Regex CrearAutorizacion();
    public static Regex Autorizacion { get; } = CrearAutorizacion();

    [GeneratedRegex(@"(?:Vto\.?|Vencimiento)\s*(?:de[l]?\s*)?C\.?A\.?[EI]\.?A?\s*:?\s*(" + Fecha + ")", Opciones)]
    private static partial Regex CrearVencimientoAutorizacionConEtiqueta();
    public static Regex VencimientoAutorizacionConEtiqueta { get; } = CrearVencimientoAutorizacionConEtiqueta();

    // ---------------------------------------------------------------- comprobante

    [GeneratedRegex(@"\b(Factura\s+de\s+Cr[eé]dito(?:\s+Electr[oó]nica)?\s+MiPyMEs?|Nota\s+de\s+Cr[eé]dito|Nota\s+de\s+D[eé]bito|Factura|Recibo)\b", Opciones)]
    private static partial Regex CrearTipoTexto();
    public static Regex TipoTexto { get; } = CrearTipoTexto();

    [GeneratedRegex(@"(?:Factura|Nota\s+de\s+(?:Cr[eé]dito|D[eé]bito)|Recibo)\s*(?:Electr[oó]nica)?\s*[""'“(]?\s*([ABCEM])\s*[""'”)]?(?=\s|$|N)", Opciones)]
    private static partial Regex CrearLetraJuntoAlTipo();
    public static Regex LetraJuntoAlTipo { get; } = CrearLetraJuntoAlTipo();

    // La letra sola en el recuadro del medio. Sin IgnoreCase: una "a" o "e" sola en minúscula es texto, no la letra.
    [GeneratedRegex(@"^\s{10,}([ABCEM])\s*$", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex CrearLetraSuelta();
    public static Regex LetraSuelta { get; } = CrearLetraSuelta();

    [GeneratedRegex(@"C[oó]d(?:igo)?\.?\s*(?:N[°º]?\.?)?\s*:?\s*0*(\d{1,3})\b", Opciones)]
    private static partial Regex CrearCodigoTipo();
    public static Regex CodigoTipo { get; } = CrearCodigoTipo();

    [GeneratedRegex(@"(?:N[°ºro.]*\s*:?\s*|Comp\.?\s*Nro\.?\s*:?\s*)?\b(\d{4,5})\s*-\s*(\d{8})\b", Opciones)]
    private static partial Regex CrearPuntoVentaYNumero();
    public static Regex PuntoVentaYNumero { get; } = CrearPuntoVentaYNumero();

    [GeneratedRegex(@"Punto\s+de\s+Venta\s*:?\s*(\d{1,5})", Opciones)]
    private static partial Regex CrearPuntoVentaConEtiqueta();
    public static Regex PuntoVentaConEtiqueta { get; } = CrearPuntoVentaConEtiqueta();

    [GeneratedRegex(@"Comp(?:robante)?\.?\s*N(?:ro|[°º])\.?\s*:?\s*(\d{1,8})", Opciones)]
    private static partial Regex CrearNumeroConEtiqueta();
    public static Regex NumeroConEtiqueta { get; } = CrearNumeroConEtiqueta();

    [GeneratedRegex(@"Fecha(?:\s+de)?\s*(?:Emisi[oó]n)?\s*:?\s*(" + Fecha + ")", Opciones)]
    private static partial Regex CrearFechaEmisionConEtiqueta();
    public static Regex FechaEmisionConEtiqueta { get; } = CrearFechaEmisionConEtiqueta();

    [GeneratedRegex("(" + Fecha + ")", Opciones)]
    private static partial Regex CrearCualquierFecha();
    public static Regex CualquierFecha { get; } = CrearCualquierFecha();

    [GeneratedRegex(@"\b(?:U\$S|USD|D[oó]lares)\b", Opciones)]
    private static partial Regex CrearDolares();
    public static Regex Dolares { get; } = CrearDolares();

    [GeneratedRegex(@"Condici[oó]n\s+de\s+(?:pago|venta)\s*:?\s*([^\n]+?)(?:\s{2,}|\s+Vendedor|\n|$)", Opciones)]
    private static partial Regex CrearCondicionVenta();
    public static Regex CondicionVenta { get; } = CrearCondicionVenta();

    // ---------------------------------------------------------------- documentos

    [GeneratedRegex(@"\b(?:20|23|24|25|26|27|30|33|34)[-.\s]?\d{8}[-.\s]?\d\b", Opciones)]
    private static partial Regex CrearCuit();
    public static Regex Cuit { get; } = CrearCuit();

    // Todo lo que está después de esta marca pertenece al cliente (receptor).
    [GeneratedRegex(@"(?:DATOS\s+DEL\s+CLIENTE|Cliente\s*:|Se[ñn]or(?:es)?\s*:|Sr\.?\s*\(?es\)?\s*:|Raz[oó]n\s+Social\s*:|Destinatario|Comprador)", Opciones)]
    private static partial Regex CrearMarcaCliente();
    public static Regex MarcaCliente { get; } = CrearMarcaCliente();

    [GeneratedRegex(@"D\.?N\.?I\.?\s*:?\s*(\d{1,2}\.?\d{3}\.?\d{3})", Opciones)]
    private static partial Regex CrearDni();
    public static Regex Dni { get; } = CrearDni();

    [GeneratedRegex(@"Consumidor\s+Final", Opciones)]
    private static partial Regex CrearConsumidorFinal();
    public static Regex ConsumidorFinal { get; } = CrearConsumidorFinal();

    [GeneratedRegex(@"(?:Cliente|Se[ñn]or(?:es)?|Raz[oó]n\s+Social)[ \t]*:[ \t]*([^\n]+?)(?:\s{2,}|\(|\n|$)", Opciones)]
    private static partial Regex CrearRazonSocialReceptor();
    public static Regex RazonSocialReceptor { get; } = CrearRazonSocialReceptor();

    // ---------------------------------------------------------------- importes

    [GeneratedRegex(@"(?:Importe\s+)?Neto\s+(?:Gravado|No\s+Gravado)?" + ImporteDespuesDeEtiqueta, Opciones)]
    private static partial Regex CrearNetoGravado();
    public static Regex NetoGravado { get; } = CrearNetoGravado();

    [GeneratedRegex(@"(?<!Neto )No\s+Gravado(?!\s+y)" + ImporteDespuesDeEtiqueta, Opciones)]
    private static partial Regex CrearNoGravado();
    public static Regex NoGravado { get; } = CrearNoGravado();

    [GeneratedRegex(@"(?<!y )Exento" + ImporteDespuesDeEtiqueta, Opciones)]
    private static partial Regex CrearExento();
    public static Regex Exento { get; } = CrearExento();

    [GeneratedRegex(@"Percep(?:ci[oó]n(?:es)?|\.)?\s+(?:de\s+)?IVA" + ImporteDespuesDeEtiqueta, Opciones)]
    private static partial Regex CrearPercepcionIva();
    public static Regex PercepcionIva { get; } = CrearPercepcionIva();

    [GeneratedRegex(@"Percep(?:ci[oó]n(?:es)?|\.)?\s+(?:de\s+)?(?:IIBB|I\.?B\.?|Ingresos\s+Brutos)" + ImporteDespuesDeEtiqueta, Opciones)]
    private static partial Regex CrearPercepcionIibb();
    public static Regex PercepcionIibb { get; } = CrearPercepcionIibb();

    [GeneratedRegex(@"(?:Importe\s+)?Otros\s+Tributos" + ImporteDespuesDeEtiqueta, Opciones)]
    private static partial Regex CrearOtrosTributos();
    public static Regex OtrosTributos { get; } = CrearOtrosTributos();

    [GeneratedRegex(@"IVA\s*(\d{1,2}(?:[.,]\d{1,2})?)\s*%" + ImporteDespuesDeEtiqueta, Opciones)]
    private static partial Regex CrearAlicuotaIva();
    public static Regex AlicuotaIva { get; } = CrearAlicuotaIva();

    [GeneratedRegex(@"(?<!Sub )(?<!Sub)\b(?:Importe\s+)?Total\b(?!\s*(?:Neto|IVA|Gravado))" + ImporteDespuesDeEtiqueta, Opciones)]
    private static partial Regex CrearTotal();
    public static Regex Total { get; } = CrearTotal();

    // ---------------------------------------------------------------- utilidades

    [GeneratedRegex(@"\W")]
    private static partial Regex CrearNoAlfanumerico();
    public static Regex NoAlfanumerico { get; } = CrearNoAlfanumerico();

    [GeneratedRegex(@"\D")]
    private static partial Regex CrearNoDigito();
    public static Regex NoDigito { get; } = CrearNoDigito();
}
