using FacturaExtractor.Application.Modelos;
using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Tests.Servicios;

public class DetectarTipoArchivoServiceTests
{
    private readonly DetectarTipoArchivoService _service = new();

    [Theory]
    [InlineData(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31 }, TipoArchivo.Pdf)]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, TipoArchivo.Imagen)]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 }, TipoArchivo.Imagen)]
    [InlineData(new byte[] { 0x49, 0x49, 0x2A, 0x00, 0x08 }, TipoArchivo.Imagen)]
    [InlineData(new byte[] { 0x4D, 0x4D, 0x00, 0x2A, 0x08 }, TipoArchivo.Imagen)]
    [InlineData(new byte[] { 0x50, 0x4B, 0x03, 0x04 }, TipoArchivo.NoSoportado)]
    [InlineData(new byte[] { 0x25, 0x50 }, TipoArchivo.NoSoportado)]
    [InlineData(new byte[0], TipoArchivo.NoSoportado)]
    public void Detecta_el_tipo_por_magic_bytes(byte[] archivo, TipoArchivo esperado)
    {
        var tipo = _service.Detectar(archivo);

        tipo.Should().Be(esperado);
    }
}
