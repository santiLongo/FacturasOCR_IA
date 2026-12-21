namespace FacturaExtractor.Application.Abstracciones;

public interface IOllamaClient
{
    Task<string?> Generar(string prompt, string schemaJson);
}
