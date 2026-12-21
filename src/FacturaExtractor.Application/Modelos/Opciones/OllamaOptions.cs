namespace FacturaExtractor.Application.Modelos.Opciones;

public class OllamaOptions
{
    public bool Habilitado { get; set; } = true;
    public string Url { get; set; } = "http://ollama:11434";
    public string Modelo { get; set; } = "qwen2.5:3b";
    public int TimeoutSegundos { get; set; } = 180;
}
