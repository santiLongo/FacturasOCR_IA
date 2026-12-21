namespace FacturaExtractor.Tests.Soporte;

// Los tests de integración necesitan pdftotext, pdftoppm, tesseract e ImageMagick instalados.
// Corren dentro del contenedor de pruebas, que define la variable; en cualquier otro lado se saltean.
public sealed class IntegracionTheoryAttribute : TheoryAttribute
{
    public const string VariableDeEntorno = "FACTURA_EXTRACTOR_INTEGRACION";

    public IntegracionTheoryAttribute()
    {
        var valor = Environment.GetEnvironmentVariable(VariableDeEntorno);
        var estaHabilitado = valor == "1";
        if (!estaHabilitado)
        {
            Skip = $"Test de integración: requiere los binarios externos y {VariableDeEntorno}=1 (correr en el contenedor de pruebas).";
        }
    }
}
