using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Application.ObtenerTexto;

public class ObtenerTextoImagenStrategy : IObtenerTextoStrategy
{
    private readonly LeerImagenConOcrService _leerImagenConOcrService;

    public ObtenerTextoImagenStrategy(LeerImagenConOcrService leerImagenConOcrService)
    {
        _leerImagenConOcrService = leerImagenConOcrService;
    }

    public async Task<string> ObtenerTexto(byte[] archivo)
    {
        var texto = await _leerImagenConOcrService.Leer(archivo);
        return texto;
    }
}
