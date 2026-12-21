using FacturaExtractor.Application.Modelos;
using Microsoft.Extensions.DependencyInjection;

namespace FacturaExtractor.Application.ObtenerTexto;

public class ObtenerTextoResolver
{
    private readonly IServiceProvider _serviceProvider;

    public ObtenerTextoResolver(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public IObtenerTextoStrategy Resolver(TipoArchivo tipoArchivo)
    {
        return tipoArchivo switch
        {
            TipoArchivo.Pdf => _serviceProvider.GetRequiredService<ObtenerTextoPdfStrategy>(),
            TipoArchivo.Imagen => _serviceProvider.GetRequiredService<ObtenerTextoImagenStrategy>(),
            _ => throw new NotSupportedException($"Tipo de archivo no soportado: {tipoArchivo}")
        };
    }
}
