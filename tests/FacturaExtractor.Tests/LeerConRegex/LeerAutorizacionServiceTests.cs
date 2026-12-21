using FacturaExtractor.Application.LeerConRegex;
using FacturaExtractor.Application.Servicios;
using FacturaExtractor.Tests.Soporte;

namespace FacturaExtractor.Tests.LeerConRegex;

public class LeerAutorizacionServiceTests
{
    private readonly LeerAutorizacionService _service = new(new ParsearFechaService());

    [Fact]
    public void Lee_el_CAE_del_texto_layout()
    {
        var texto = Fixtures.LeerTexto("factura_a_electronica.layout.txt");

        var lectura = _service.Leer(texto);

        lectura.Should().Be(new LecturaAutorizacion("CAE", "86395381748514", new DateOnly(2026, 10, 10)));
    }

    [Fact]
    public void Lee_el_CAE_del_texto_OCR_con_N0_porciento()
    {
        var texto = Fixtures.LeerTexto("factura_a_foto.ocr.txt");

        var lectura = _service.Leer(texto);

        lectura.Should().Be(new LecturaAutorizacion("CAE", "86395381748514", new DateOnly(2026, 10, 10)));
    }

    [Fact]
    public void Lee_el_CAI_de_una_factura_manual()
    {
        var texto = Fixtures.LeerTexto("factura_b_manual_cai.txt");

        var lectura = _service.Leer(texto);

        lectura.Should().Be(new LecturaAutorizacion("CAI", "51234567890123", new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public void Foto_cortada_sin_autorizacion_devuelve_todo_null()
    {
        var texto = Fixtures.LeerTexto("factura_a_foto_cortada.ocr.txt");

        var lectura = _service.Leer(texto);

        lectura.Should().Be(new LecturaAutorizacion(null, null, null));
    }

    [Fact]
    public void Lee_el_CAEA()
    {
        var texto = "C.A.E.A. Nro: 12345678901234\nVto: 15/01/2026";

        var lectura = _service.Leer(texto);

        lectura.Should().Be(new LecturaAutorizacion("CAEA", "12345678901234", new DateOnly(2026, 1, 15)));
    }
}
