namespace FacturaExtractor.Application.Modelos.Opciones;

public class FacturaExtractorOptions
{
    public const string Seccion = "FacturaExtractor";

    public string ApiKey { get; set; } = string.Empty;
    public int MaxPaginas { get; set; } = 3;
    public int TimeoutProcesoSegundos { get; set; } = 30;
    public string ImageMagickEjecutable { get; set; } = "magick";
    public OllamaOptions Ollama { get; set; } = new();
}
