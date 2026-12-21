using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Tests.Servicios;

public class ParsearFechaServiceTests
{
    private readonly ParsearFechaService _service = new();

    [Theory]
    [InlineData("15/03/2026")]
    [InlineData("15-03-2026")]
    [InlineData("2026-03-15")]
    [InlineData("20260315")]
    [InlineData("15/03/26")]
    [InlineData("15-03-26")]
    public void Acepta_los_formatos_de_fecha(string texto)
    {
        var fecha = _service.Parsear(texto);

        fecha.Should().Be(new DateOnly(2026, 3, 15));
    }

    [Fact]
    public void Acepta_dia_y_mes_de_un_digito()
    {
        var fecha = _service.Parsear("7/3/2026");

        fecha.Should().Be(new DateOnly(2026, 3, 7));
    }

    [Fact]
    public void Anio_fuera_de_rango_devuelve_null()
    {
        var fecha = _service.Parsear("24/09/1996");

        fecha.Should().BeNull();
    }

    [Fact]
    public void Texto_invalido_devuelve_null()
    {
        var fecha = _service.Parsear("32/13/2026");

        fecha.Should().BeNull();
    }

    [Fact]
    public void Null_devuelve_null()
    {
        var fecha = _service.Parsear(null);

        fecha.Should().BeNull();
    }
}
