namespace FacturaExtractor.Application.Abstracciones;

public interface IPdfRenderizador
{
    Task<List<byte[]>> RenderizarPaginas(byte[] pdf);
}
