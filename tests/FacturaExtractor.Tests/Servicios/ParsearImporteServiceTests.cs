using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Tests.Servicios;

public class ParsearImporteServiceTests
{
    private readonly ParsearImporteService _service = new();

    [Theory]
    [InlineData("1.234.567,89")]
    [InlineData("1,234,567.89")]
    [InlineData("1234567.89")]
    [InlineData("1234567,89")]
    [InlineData("$ 1.234.567,89")]
    [InlineData("$1,234,567.89")]
    public void Acepta_los_formatos_de_importe(string texto)
    {
        var importe = _service.Parsear(texto);

        importe.Should().Be(1234567.89m);
    }

    [Fact]
    public void Redondea_a_dos_decimales()
    {
        var importe = _service.Parsear("10.567");

        importe.Should().Be(10.57m);
    }

    [Fact]
    public void Texto_sin_numero_devuelve_null()
    {
        var importe = _service.Parsear("abc");

        importe.Should().BeNull();
    }

    [Fact]
    public void Vacio_devuelve_null()
    {
        var importe = _service.Parsear("");

        importe.Should().BeNull();
    }
}
