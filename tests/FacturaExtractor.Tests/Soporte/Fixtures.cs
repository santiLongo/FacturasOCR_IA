namespace FacturaExtractor.Tests.Soporte;

public static class Fixtures
{
    public static string RutaDe(string nombreArchivo)
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "Fixtures", nombreArchivo);
        return ruta;
    }

    public static string LeerTexto(string nombreArchivo)
    {
        var ruta = RutaDe(nombreArchivo);
        var texto = File.ReadAllText(ruta);
        return texto;
    }

    public static byte[] LeerBytes(string nombreArchivo)
    {
        var ruta = RutaDe(nombreArchivo);
        var bytes = File.ReadAllBytes(ruta);
        return bytes;
    }
}
