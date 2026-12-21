namespace FacturaExtractor.Application.ObtenerTexto;

public interface IObtenerTextoStrategy
{
    Task<string> ObtenerTexto(byte[] archivo);
}
