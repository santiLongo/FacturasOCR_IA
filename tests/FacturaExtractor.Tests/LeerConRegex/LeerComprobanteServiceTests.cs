using FacturaExtractor.Application.LeerConRegex;
using FacturaExtractor.Application.Servicios;
using FacturaExtractor.Tests.Soporte;

namespace FacturaExtractor.Tests.LeerConRegex;

public class LeerComprobanteServiceTests
{
    private readonly LeerComprobanteService _service = new(new ParsearFechaService());

    [Fact]
    public void Lee_los_datos_del_comprobante_del_texto_layout()
    {
        var texto = Fixtures.LeerTexto("factura_a_electronica.layout.txt");

        var lectura = _service.Leer(texto);

        lectura.TipoComprobante.Should().Be(1);
        lectura.Letra.Should().Be("A");
        lectura.PuntoVenta.Should().Be(216);
        lectura.Numero.Should().Be(8027);
        lectura.FechaEmision.Should().Be(new DateOnly(2026, 9, 30));
        lectura.CondicionVenta.Should().Be("CTDO - 7 DÍAS FF");
    }

    [Fact]
    public void Lee_los_datos_del_comprobante_de_una_factura_manual()
    {
        var texto = Fixtures.LeerTexto("factura_b_manual_cai.txt");

        var lectura = _service.Leer(texto);

        lectura.TipoComprobante.Should().Be(6);
        lectura.PuntoVenta.Should().Be(3);
        lectura.Numero.Should().Be(12345);
        lectura.FechaEmision.Should().Be(new DateOnly(2026, 3, 15));
    }

    [Fact]
    public void Sin_codigo_legible_arma_el_tipo_con_texto_y_letra()
    {
        var texto = Fixtures.LeerTexto("factura_a_foto_cortada.ocr.txt");

        var lectura = _service.Leer(texto);

        lectura.TipoComprobante.Should().Be(1);
        lectura.TipoTexto.Should().Be("Factura");
    }

    [Fact]
    public void Toma_la_letra_suelta_del_recuadro_si_no_esta_junto_al_tipo()
    {
        var texto = "NOTA DE CREDITO\n                  B\nN° 0001-00000010";

        var lectura = _service.Leer(texto);

        lectura.Letra.Should().Be("B");
        lectura.TipoComprobante.Should().Be(8);
    }

    [Fact]
    public void Sin_pto_vta_con_guion_usa_las_etiquetas()
    {
        var texto = "Factura C\nPunto de Venta: 00005   Comp. Nro: 00000123\nFecha de Emisión: 01/02/2026";

        var lectura = _service.Leer(texto);

        lectura.PuntoVenta.Should().Be(5);
        lectura.Numero.Should().Be(123);
        lectura.FechaEmision.Should().Be(new DateOnly(2026, 2, 1));
    }

    [Fact]
    public void Con_dolares_la_moneda_es_DOL()
    {
        var texto = "Factura E\nTotal U$S 1.000,00";

        var lectura = _service.Leer(texto);

        lectura.Moneda.Should().Be("DOL");
    }

    [Fact]
    public void Sin_dolares_no_informa_moneda()
    {
        var texto = Fixtures.LeerTexto("factura_a_electronica.layout.txt");

        var lectura = _service.Leer(texto);

        lectura.Moneda.Should().BeNull();
    }
}
