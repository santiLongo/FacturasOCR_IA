using FacturaExtractor.Application.Modelos;
using FacturaExtractor.Application.Servicios;
using Microsoft.Extensions.Time.Testing;

namespace FacturaExtractor.Tests.Servicios;

public class ValidarFacturaServiceTests
{
    private static readonly DateTimeOffset Hoy = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private readonly ValidarFacturaService _service = new(new ValidarCuitService(), new FakeTimeProvider(Hoy));
    private readonly LecturaFactura _lecturaVacia = new();

    private static FacturaData FacturaValida()
    {
        var factura = new FacturaData
        {
            TipoComprobante = 1,
            TipoComprobanteDesc = "Factura A",
            Letra = "A",
            PuntoVenta = 216,
            Numero = 8027,
            NumeroFormateado = "00216-00008027",
            FechaEmision = new DateOnly(2026, 9, 30),
            Moneda = "PES",
            EmisorCuit = "30627062490",
            ReceptorTipoDoc = 80,
            ReceptorNroDoc = "30707514627",
            NetoGravado = 599569.43m,
            Iva = new List<AlicuotaIva> { new(21m, 125909.58m) },
            IvaTotal = 125909.58m,
            Total = 725479.01m,
            AutorizacionTipo = "CAE",
            AutorizacionCodigo = "86395381748514",
            AutorizacionVencimiento = new DateOnly(2026, 10, 10)
        };
        return factura;
    }

    [Fact]
    public void Factura_valida_no_tiene_errors_ni_warnings()
    {
        var resultado = _service.Validar(FacturaValida(), _lecturaVacia, null);

        resultado.Errors.Should().BeEmpty();
        resultado.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Cada_obligatorio_faltante_es_error()
    {
        var factura = new FacturaData();

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Errors.Should().Equal(new Dictionary<string, string>
        {
            ["tipoComprobante"] = "No se pudo leer",
            ["letra"] = "No se pudo leer",
            ["puntoVenta"] = "No se pudo leer",
            ["numero"] = "No se pudo leer",
            ["fechaEmision"] = "No se pudo leer",
            ["emisorCuit"] = "No se pudo leer",
            ["receptorTipoDoc"] = "No se pudo leer",
            ["receptorNroDoc"] = "No se pudo leer",
            ["total"] = "No se pudo leer",
            ["autorizacionTipo"] = "No se pudo leer",
            ["autorizacionCodigo"] = "No se pudo leer"
        });
    }

    [Fact]
    public void Obligatorio_vacio_es_error()
    {
        var factura = FacturaValida() with { ReceptorNroDoc = "" };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Errors.Should().ContainKey("receptorNroDoc").WhoseValue.Should().Be("No se pudo leer");
    }

    [Fact]
    public void Cuit_emisor_con_digito_verificador_invalido_es_error()
    {
        var factura = FacturaValida() with { EmisorCuit = "30627062491" };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Errors.Should().ContainKey("emisorCuit").WhoseValue.Should().Be("CUIT inválido (dígito verificador): 30627062491");
    }

    [Theory]
    [InlineData(80)]
    [InlineData(86)]
    public void Cuit_receptor_invalido_es_error_si_es_cuit_o_cuil(int tipoDoc)
    {
        var factura = FacturaValida() with { ReceptorTipoDoc = tipoDoc, ReceptorNroDoc = "30707514620" };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Errors.Should().ContainKey("receptorNroDoc").WhoseValue.Should().Be("CUIT inválido (dígito verificador): 30707514620");
    }

    [Fact]
    public void Dni_del_receptor_no_se_valida_como_cuit()
    {
        var factura = FacturaValida() with { ReceptorTipoDoc = 96, ReceptorNroDoc = "12345678" };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Codigo_de_autorizacion_sin_14_digitos_es_error()
    {
        var factura = FacturaValida() with { AutorizacionCodigo = "8639538174851" };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Errors.Should().ContainKey("autorizacionCodigo").WhoseValue.Should().Be("Debe tener 14 dígitos: 8639538174851");
    }

    [Fact]
    public void Total_menor_o_igual_a_cero_es_error()
    {
        var factura = FacturaValida() with { Total = 0m, NetoGravado = null, Iva = new(), IvaTotal = null };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Errors.Should().ContainKey("total").WhoseValue.Should().Be("Total inválido: 0");
    }

    [Fact]
    public void Codigo_de_comprobante_fuera_del_catalogo_es_error()
    {
        var factura = FacturaValida() with { TipoComprobante = 999 };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Errors.Should().ContainKey("tipoComprobante").WhoseValue.Should().Be("Código de comprobante desconocido: 999");
    }

    [Fact]
    public void Suma_de_importes_que_no_cuadra_con_el_total_es_warning()
    {
        var factura = FacturaValida() with { IvaTotal = 100000.57m };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Warnings.Should().ContainKey("total").WhoseValue.Should().Be("No cuadra: suma de importes 699570.00 vs total 725479.01");
    }

    [Fact]
    public void Diferencia_de_importes_dentro_de_la_tolerancia_no_es_warning()
    {
        var factura = FacturaValida() with { IvaTotal = 125909.63m };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Warnings.Should().NotContainKey("total");
    }

    [Fact]
    public void Sin_importes_para_sumar_no_hay_warning_de_total()
    {
        var factura = FacturaValida() with { NetoGravado = null, Iva = new(), IvaTotal = null };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Warnings.Should().NotContainKey("total");
    }

    [Fact]
    public void Vencimiento_anterior_a_la_emision_es_warning()
    {
        var factura = FacturaValida() with { AutorizacionVencimiento = new DateOnly(2026, 9, 1) };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Warnings.Should().ContainKey("autorizacionVencimiento").WhoseValue.Should().Be("CAE vencido al emitir (2026-09-01 < 2026-09-30)");
    }

    [Fact]
    public void Letra_leida_distinta_a_la_del_tipo_es_warning()
    {
        var lecturaRegex = new LecturaFactura { Letra = "B" };

        var resultado = _service.Validar(FacturaValida(), lecturaRegex, null);

        resultado.Warnings.Should().ContainKey("letra").WhoseValue.Should().Be("La letra impresa (B) no coincide con el tipo 1 (A)");
    }

    [Fact]
    public void Letra_leida_por_IA_se_usa_si_el_texto_no_la_tiene()
    {
        var lecturaIa = new LecturaFactura { Letra = "C" };

        var resultado = _service.Validar(FacturaValida(), _lecturaVacia, lecturaIa);

        resultado.Warnings.Should().ContainKey("letra").WhoseValue.Should().Be("La letra impresa (C) no coincide con el tipo 1 (A)");
    }

    [Fact]
    public void Receptor_igual_al_emisor_es_warning()
    {
        var factura = FacturaValida() with { ReceptorNroDoc = "30627062490" };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Warnings.Should().ContainKey("receptorNroDoc").WhoseValue.Should().Be("Es igual al CUIT del emisor");
    }

    [Fact]
    public void Fecha_de_emision_futura_es_warning()
    {
        var factura = FacturaValida() with { FechaEmision = new DateOnly(2026, 12, 8), AutorizacionVencimiento = new DateOnly(2026, 12, 18) };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Warnings.Should().ContainKey("fechaEmision").WhoseValue.Should().Be("Fecha futura: 2026-12-08");
    }

    [Fact]
    public void Fecha_de_emision_de_hoy_no_es_warning()
    {
        var factura = FacturaValida() with { FechaEmision = new DateOnly(2026, 12, 7), AutorizacionVencimiento = new DateOnly(2026, 12, 17) };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Warnings.Should().NotContainKey("fechaEmision");
    }

    [Fact]
    public void Lo_que_es_error_se_quita_de_warnings()
    {
        var factura = FacturaValida() with { Total = -5m };

        var resultado = _service.Validar(factura, _lecturaVacia, null);

        resultado.Errors.Should().ContainKey("total").WhoseValue.Should().Be("Total inválido: -5");
        resultado.Warnings.Should().NotContainKey("total");
    }
}
