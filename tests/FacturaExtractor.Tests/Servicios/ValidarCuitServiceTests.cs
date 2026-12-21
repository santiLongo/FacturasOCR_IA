using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Tests.Servicios;

public class ValidarCuitServiceTests
{
    private readonly ValidarCuitService _service = new();

    [Fact]
    public void Cuit_con_digito_verificador_correcto_es_valido()
    {
        var esValido = _service.EsValido("30627062490");

        esValido.Should().BeTrue();
    }

    [Fact]
    public void Cuit_con_digito_verificador_incorrecto_es_invalido()
    {
        var esValido = _service.EsValido("30627062491");

        esValido.Should().BeFalse();
    }

    [Fact]
    public void Cuit_de_10_digitos_es_invalido()
    {
        var esValido = _service.EsValido("3062706249");

        esValido.Should().BeFalse();
    }

    [Fact]
    public void Cuit_null_es_invalido()
    {
        var esValido = _service.EsValido(null);

        esValido.Should().BeFalse();
    }
}
