namespace FacturaExtractor.Application.Abstracciones;

public interface IImagenPreprocesador
{
    Task<byte[]> Preprocesar(byte[] imagen);
}
