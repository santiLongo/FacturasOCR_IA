namespace FacturaExtractor.Application.Abstracciones;

public interface IOcrMotor
{
    Task<string> LeerTexto(byte[] imagen);
}
