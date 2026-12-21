using FacturaExtractor.Application.LeerConRegex;
using FacturaExtractor.Application.Modelos;
using FacturaExtractor.Application.Servicios;
using FacturaExtractor.Tests.Soporte;

namespace FacturaExtractor.Tests.LeerConRegex;

public class LeerImportesServiceTests
{
    private readonly LeerImportesService _service = new(new ParsearImporteService());

    [Fact]
    public void Lee_los_importes_del_texto_layout()
    {
        var texto = Fixtures.LeerTexto("factura_a_electronica.layout.txt");

        var lectura = _service.Leer(texto);

        lectura.NetoGravado.Should().Be(599569.43m);
        lectura.Iva.Should().BeEquivalentTo(new[] { new AlicuotaIva(21m, 125909.58m) });
        lectura.Total.Should().Be(725479.01m);
    }

    [Fact]
    public void Lee_el_total_de_una_factura_manual()
    {
        var texto = Fixtures.LeerTexto("factura_b_manual_cai.txt");

        var lectura = _service.Leer(texto);

        lectura.Total.Should().Be(12100.00m);
    }

    [Fact]
    public void No_confunde_no_gravado_y_exento_con_sus_importes_individuales()
    {
        var texto = "No Gravado y Exento   100,00\nNo Gravado   20,00\nExento   30,00\n";

        var lectura = _service.Leer(texto);

        lectura.NoGravado.Should().Be(20m);
        lectura.Exento.Should().Be(30m);
    }

    [Fact]
    public void Lee_percepciones_y_otros_tributos()
    {
        var texto = "Percepción IVA   10,00\nPercepción IIBB   20,00\nOtros Tributos   5,00\n";

        var lectura = _service.Leer(texto);

        lectura.PercepcionIva.Should().Be(10m);
        lectura.PercepcionIibb.Should().Be(20m);
        lectura.OtrosTributos.Should().Be(5m);
    }

    [Fact]
    public void El_total_no_toma_total_neto_ni_total_iva()
    {
        var texto = "TOTAL   $ 100,00\nTotal IVA   21,00\nTotal Neto   79,00\n";

        var lectura = _service.Leer(texto);

        lectura.Total.Should().Be(100m);
    }
}
