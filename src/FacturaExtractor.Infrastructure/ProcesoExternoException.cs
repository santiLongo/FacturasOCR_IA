namespace FacturaExtractor.Infrastructure;

public class ProcesoExternoException : Exception
{
    public ProcesoExternoException(string mensaje, Exception? causa = null)
        : base(mensaje, causa)
    {
    }
}
