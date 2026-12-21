using FacturaExtractor.Application.LeerConRegex;
using FacturaExtractor.Application.Modelos;
using FacturaExtractor.Application.Servicios;
using FacturaExtractor.Tests.Soporte;

namespace FacturaExtractor.Tests.LeerConRegex;

public class LeerFacturaConRegexServiceTests
{
    private readonly LeerFacturaConRegexService _service = new(
        new LeerAutorizacionService(new ParsearFechaService()),
        new LeerComprobanteService(new ParsearFechaService()),
        new LeerDocumentosService(new ValidarCuitService()),
        new LeerImportesService(new ParsearImporteService()));

    [Fact]
    public void Arma_la_lectura_completa_con_los_datos_de_cada_servicio()
    {
        var texto = Fixtures.LeerTexto("factura_a_electronica.layout.txt");

        var lectura = _service.Leer(texto);

        var esperado = new LecturaFactura
        {
            TipoComprobante = 1,
            TipoTexto = "Factura",
            Letra = "A",
            PuntoVenta = 216,
            Numero = 8027,
            FechaEmision = new DateOnly(2026, 9, 30),
            CondicionVenta = "CTDO - 7 DÍAS FF",
            EmisorCuit = "30627062490",
            ReceptorTipoDoc = 80,
            ReceptorNroDoc = "30707514627",
            ReceptorRazonSocial = "GRA FER S R L",
            NetoGravado = 599569.43m,
            Iva = new List<AlicuotaIva> { new(21m, 125909.58m) },
            Total = 725479.01m,
            AutorizacionTipo = "CAE",
            AutorizacionCodigo = "86395381748514",
            AutorizacionVencimiento = new DateOnly(2026, 10, 10)
        };
        lectura.Should().BeEquivalentTo(esperado);
    }

    [Fact]
    public void Normaliza_saltos_de_linea_de_windows()
    {
        var texto = "Factura B\r\nN° 0003-00012345\r\nTOTAL $ 12.100,00\r\n";

        var lectura = _service.Leer(texto);

        lectura.PuntoVenta.Should().Be(3);
        lectura.Total.Should().Be(12100m);
    }
}
