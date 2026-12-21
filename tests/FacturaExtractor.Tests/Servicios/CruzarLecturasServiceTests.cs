using FacturaExtractor.Application.Modelos;
using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Tests.Servicios;

public class CruzarLecturasServiceTests
{
    private readonly CruzarLecturasService _service = new(new ValidarCuitService());

    [Fact]
    public void Null_en_texto_y_en_IA_da_null_sin_warning()
    {
        var regex = new LecturaFactura();
        var ia = new LecturaFactura();

        var resultado = _service.Cruzar(regex, ia);

        resultado.Data.PuntoVenta.Should().BeNull();
        resultado.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Solo_texto_usa_texto_sin_warning()
    {
        var regex = new LecturaFactura { PuntoVenta = 216 };
        var ia = new LecturaFactura();

        var resultado = _service.Cruzar(regex, ia);

        resultado.Data.PuntoVenta.Should().Be(216);
        resultado.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Solo_IA_usa_IA_sin_warning()
    {
        var regex = new LecturaFactura();
        var ia = new LecturaFactura { PuntoVenta = 216 };

        var resultado = _service.Cruzar(regex, ia);

        resultado.Data.PuntoVenta.Should().Be(216);
        resultado.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Iguales_usa_texto_sin_warning()
    {
        var regex = new LecturaFactura { AutorizacionTipo = "CAE", Total = 100.00m };
        var ia = new LecturaFactura { AutorizacionTipo = " cae ", Total = 100.04m };

        var resultado = _service.Cruzar(regex, ia);

        resultado.Data.AutorizacionTipo.Should().Be("CAE");
        resultado.Data.Total.Should().Be(100.00m);
        resultado.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Distintos_con_IA_valida_y_texto_invalido_usa_IA()
    {
        var regex = new LecturaFactura { EmisorCuit = "30627062491" };
        var ia = new LecturaFactura { EmisorCuit = "30627062490" };

        var resultado = _service.Cruzar(regex, ia);

        resultado.Data.EmisorCuit.Should().Be("30627062490");
        resultado.Warnings.Should().Equal(new Dictionary<string, string>
        {
            ["emisorCuit"] = "Lecturas distintas: texto=30627062491, IA=30627062490. Se usó IA (el otro es inválido)."
        });
    }

    [Fact]
    public void Distintos_en_cualquier_otro_caso_usa_texto()
    {
        var regex = new LecturaFactura { FechaEmision = new DateOnly(2026, 9, 30), Total = 725479.01m };
        var ia = new LecturaFactura { FechaEmision = new DateOnly(2026, 9, 3), Total = 599569.43m };

        var resultado = _service.Cruzar(regex, ia);

        resultado.Data.FechaEmision.Should().Be(new DateOnly(2026, 9, 30));
        resultado.Data.Total.Should().Be(725479.01m);
        resultado.Warnings.Should().Equal(new Dictionary<string, string>
        {
            ["fechaEmision"] = "Lecturas distintas: texto=2026-09-30, IA=2026-09-03. Se usó texto.",
            ["total"] = "Lecturas distintas: texto=725479.01, IA=599569.43. Se usó texto."
        });
    }

    [Fact]
    public void Sin_lectura_de_IA_usa_solo_texto()
    {
        var regex = new LecturaFactura { Numero = 8027 };

        var resultado = _service.Cruzar(regex, null);

        resultado.Data.Numero.Should().Be(8027);
        resultado.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Secundarios_usan_texto_y_si_falta_IA()
    {
        var regex = new LecturaFactura { ReceptorRazonSocial = "GRA FER S R L" };
        var ia = new LecturaFactura
        {
            ReceptorRazonSocial = "GRAFER SRL",
            NetoGravado = 100m,
            AutorizacionVencimiento = new DateOnly(2026, 10, 10)
        };

        var resultado = _service.Cruzar(regex, ia);

        resultado.Data.ReceptorRazonSocial.Should().Be("GRA FER S R L");
        resultado.Data.NetoGravado.Should().Be(100m);
        resultado.Data.AutorizacionVencimiento.Should().Be(new DateOnly(2026, 10, 10));
        resultado.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Datos_del_emisor_y_condiciones_de_iva_salen_solo_de_IA()
    {
        var regex = new LecturaFactura();
        var ia = new LecturaFactura
        {
            EmisorRazonSocial = "LUIS A. CARRIZO Y CIA SRL",
            EmisorCondicionIva = "Responsable Inscripto",
            ReceptorCondicionIva = "Responsable Inscripto",
            CondicionVenta = "Contado",
            Exento = 10m
        };

        var resultado = _service.Cruzar(regex, ia);

        resultado.Data.EmisorRazonSocial.Should().Be("LUIS A. CARRIZO Y CIA SRL");
        resultado.Data.EmisorCondicionIva.Should().Be("Responsable Inscripto");
        resultado.Data.ReceptorCondicionIva.Should().Be("Responsable Inscripto");
        resultado.Data.CondicionVenta.Should().BeNull();
        resultado.Data.Exento.Should().BeNull();
    }

    [Fact]
    public void Iva_total_es_la_suma_de_alicuotas_y_si_no_hay_usa_IA()
    {
        var regexConAlicuotas = new LecturaFactura
        {
            Iva = new List<AlicuotaIva> { new(21m, 100.10m), new(10.5m, 50.05m) }
        };
        var regexSinAlicuotas = new LecturaFactura();
        var ia = new LecturaFactura { IvaTotal = 999m };

        var conAlicuotas = _service.Cruzar(regexConAlicuotas, ia);
        var sinAlicuotas = _service.Cruzar(regexSinAlicuotas, ia);

        conAlicuotas.Data.IvaTotal.Should().Be(150.15m);
        sinAlicuotas.Data.IvaTotal.Should().Be(999m);
        sinAlicuotas.Data.Iva.Should().BeEmpty();
    }

    [Fact]
    public void Letra_y_descripcion_salen_del_catalogo_si_el_tipo_se_conoce()
    {
        var regex = new LecturaFactura { TipoComprobante = 1, Letra = "B", TipoTexto = "Recibo" };

        var resultado = _service.Cruzar(regex, null);

        resultado.Data.Letra.Should().Be("A");
        resultado.Data.TipoComprobanteDesc.Should().Be("Factura A");
    }

    [Fact]
    public void Sin_tipo_conocido_la_letra_y_descripcion_son_texto_o_IA()
    {
        var regex = new LecturaFactura { TipoTexto = "Factura" };
        var ia = new LecturaFactura { Letra = "X" };

        var resultado = _service.Cruzar(regex, ia);

        resultado.Data.TipoComprobante.Should().BeNull();
        resultado.Data.Letra.Should().Be("X");
        resultado.Data.TipoComprobanteDesc.Should().Be("Factura X");
    }

    [Fact]
    public void Moneda_por_defecto_es_PES()
    {
        var resultado = _service.Cruzar(new LecturaFactura(), null);

        resultado.Data.Moneda.Should().Be("PES");
    }

    [Fact]
    public void Moneda_usa_IA_si_el_texto_no_la_informa()
    {
        var resultado = _service.Cruzar(new LecturaFactura(), new LecturaFactura { Moneda = "DOL" });

        resultado.Data.Moneda.Should().Be("DOL");
    }

    [Fact]
    public void Tipo_doc_del_receptor_usa_texto_y_si_falta_IA()
    {
        var resultado = _service.Cruzar(new LecturaFactura(), new LecturaFactura { ReceptorTipoDoc = 96 });

        resultado.Data.ReceptorTipoDoc.Should().Be(96);
    }

    [Fact]
    public void Numero_formateado_con_pto_vta_y_numero()
    {
        var regex = new LecturaFactura { PuntoVenta = 216, Numero = 8027 };

        var resultado = _service.Cruzar(regex, null);

        resultado.Data.NumeroFormateado.Should().Be("00216-00008027");
    }

    [Fact]
    public void Numero_formateado_es_null_si_falta_el_numero()
    {
        var regex = new LecturaFactura { PuntoVenta = 216 };

        var resultado = _service.Cruzar(regex, null);

        resultado.Data.NumeroFormateado.Should().BeNull();
    }
}
