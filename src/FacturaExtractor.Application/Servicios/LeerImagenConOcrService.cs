using FacturaExtractor.Application.Abstracciones;

namespace FacturaExtractor.Application.Servicios;

public class LeerImagenConOcrService
{
    private readonly IImagenPreprocesador _imagenPreprocesador;
    private readonly IOcrMotor _ocrMotor;

    public LeerImagenConOcrService(IImagenPreprocesador imagenPreprocesador, IOcrMotor ocrMotor)
    {
        _imagenPreprocesador = imagenPreprocesador;
        _ocrMotor = ocrMotor;
    }

    public async Task<string> Leer(byte[] imagen)
    {
        var imagenPreprocesada = await _imagenPreprocesador.Preprocesar(imagen);
        var texto = await _ocrMotor.LeerTexto(imagenPreprocesada);
        return texto;
    }
}
