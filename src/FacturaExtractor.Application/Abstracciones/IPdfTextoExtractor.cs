namespace FacturaExtractor.Application.Abstracciones;

public interface IPdfTextoExtractor
{
    Task<string> ExtraerTexto(byte[] pdf);
}
