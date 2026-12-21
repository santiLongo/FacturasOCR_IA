using FacturaExtractor.Application.LeerConRegex;
using FacturaExtractor.Application.Servicios;
using FacturaExtractor.Tests.Soporte;

namespace FacturaExtractor.Tests.LeerConRegex;

public class LeerDocumentosServiceTests
{
    private readonly LeerDocumentosService _service = new(new ValidarCuitService());

    [Fact]
    public void Lee_emisor_y_receptor_del_texto_layout()
    {
        var texto = Fixtures.LeerTexto("factura_a_electronica.layout.txt");

        var lectura = _service.Leer(texto);

        lectura.Should().Be(new LecturaDocumentos("30627062490", 80, "30707514627", "GRA FER S R L"));
    }

    [Fact]
    public void Consumidor_final_es_documento_0_tipo_99()
    {
        var texto = "Factura B\nCUIT: 30-62706249-0\nCliente: Consumidor Final\n";

        var lectura = _service.Leer(texto);

        lectura.ReceptorNroDoc.Should().Be("0");
        lectura.ReceptorTipoDoc.Should().Be(99);
    }

    [Fact]
    public void Receptor_con_DNI_es_tipo_96()
    {
        var texto = "Factura B\nCUIT: 30-62706249-0\nCliente: JUAN PEREZ   DNI: 12.345.678\n";

        var lectura = _service.Leer(texto);

        lectura.ReceptorNroDoc.Should().Be("12345678");
        lectura.ReceptorTipoDoc.Should().Be(96);
    }

    [Fact]
    public void Sin_marca_de_cliente_el_primer_cuit_es_del_emisor_y_el_segundo_del_receptor()
    {
        var texto = "CUIT 30-62706249-0\nCUIT 30-70751462-7\n";

        var lectura = _service.Leer(texto);

        lectura.EmisorCuit.Should().Be("30627062490");
        lectura.ReceptorNroDoc.Should().Be("30707514627");
    }

    [Fact]
    public void El_receptor_nunca_es_igual_al_emisor()
    {
        var texto = "CUIT 30-62706249-0\nCliente: X\nCUIT 30-62706249-0\n";

        var lectura = _service.Leer(texto);

        lectura.EmisorCuit.Should().Be("30627062490");
        lectura.ReceptorNroDoc.Should().BeNull();
    }

    [Fact]
    public void Ignora_los_cuits_con_digito_verificador_invalido()
    {
        var texto = "CUIT 30-62706249-1\nCUIT 30-62706249-0\n";

        var lectura = _service.Leer(texto);

        lectura.EmisorCuit.Should().Be("30627062490");
    }
}
