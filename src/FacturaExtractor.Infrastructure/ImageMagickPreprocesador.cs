using FacturaExtractor.Application.Abstracciones;
using FacturaExtractor.Application.Modelos.Opciones;
using Microsoft.Extensions.Options;

namespace FacturaExtractor.Infrastructure;

public class ImageMagickPreprocesador : IImagenPreprocesador
{
    private readonly ProcesoExternoRunner _procesoExternoRunner;
    private readonly FacturaExtractorOptions _opciones;

    public ImageMagickPreprocesador(ProcesoExternoRunner procesoExternoRunner, IOptions<FacturaExtractorOptions> opciones)
    {
        _procesoExternoRunner = procesoExternoRunner;
        _opciones = opciones.Value;
    }

    // "1800x1800<" solo agranda: a las fotos chicas agrandarlas les mejora el OCR; las grandes no se tocan.
    public async Task<byte[]> Preprocesar(byte[] imagen)
    {
        var argumentos = new[]
        {
            "-",
            "-auto-orient",
            "-colorspace", "Gray",
            "-normalize",
            "-resize", "1800x1800<",
            "png:-"
        };
        var imagenPreprocesada = await _procesoExternoRunner.Ejecutar(_opciones.ImageMagickEjecutable, argumentos, imagen);
        return imagenPreprocesada;
    }
}
