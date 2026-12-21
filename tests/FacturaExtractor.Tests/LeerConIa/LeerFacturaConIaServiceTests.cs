using FacturaExtractor.Application.Abstracciones;
using FacturaExtractor.Application.LeerConIa;
using FacturaExtractor.Application.Modelos;
using FacturaExtractor.Application.Modelos.Opciones;
using FacturaExtractor.Application.Servicios;
using Microsoft.Extensions.Options;

namespace FacturaExtractor.Tests.LeerConIa;

public class LeerFacturaConIaServiceTests
{
    private const string RespuestaValida = """
        {
          "tipo_comprobante": "Factura",
          "letra": "a",
          "codigo_tipo": 99,
          "punto_venta": 216,
          "numero": "00008027",
          "fecha_emision": "2026-09-30",
          "emisor_cuit": "30-62706249-0",
          "emisor_razon_social": "LUIS A. CARRIZO Y CIA SRL",
          "emisor_condicion_iva": "Responsable Inscripto",
          "receptor_documento": "30-70751462-7",
          "receptor_razon_social": "GRA FER S R L",
          "receptor_condicion_iva": "Responsable Inscripto",
          "autorizacion_tipo": "CAE",
          "autorizacion_codigo": "86395381748514",
          "autorizacion_vencimiento": "2026-10-10",
          "neto_gravado": 599569.43,
          "iva_total": "125909.58",
          "total": 725479.01,
          "moneda": "PES"
        }
        """;

    private readonly IOllamaClient _ollamaClient = Substitute.For<IOllamaClient>();

    private LeerFacturaConIaService CrearService(bool iaHabilitada = true)
    {
        var opciones = new FacturaExtractorOptions { Ollama = new OllamaOptions { Habilitado = iaHabilitada } };
        var service = new LeerFacturaConIaService(
            _ollamaClient,
            Options.Create(opciones),
            new ParsearFechaService(),
            new ParsearImporteService());
        return service;
    }

    [Fact]
    public async Task Con_JSON_valido_mapea_la_lectura()
    {
        _ollamaClient.Generar(Arg.Any<string>(), Arg.Any<string>()).Returns(RespuestaValida);
        var service = CrearService();

        var resultado = await service.Leer("texto de la factura");

        resultado.Error.Should().BeNull();
        var esperado = new LecturaFactura
        {
            TipoComprobante = 1,
            TipoTexto = "Factura",
            Letra = "A",
            PuntoVenta = 216,
            Numero = 8027,
            FechaEmision = new DateOnly(2026, 9, 30),
            Moneda = "PES",
            EmisorCuit = "30627062490",
            EmisorRazonSocial = "LUIS A. CARRIZO Y CIA SRL",
            EmisorCondicionIva = "Responsable Inscripto",
            ReceptorTipoDoc = 80,
            ReceptorNroDoc = "30707514627",
            ReceptorRazonSocial = "GRA FER S R L",
            ReceptorCondicionIva = "Responsable Inscripto",
            NetoGravado = 599569.43m,
            IvaTotal = 125909.58m,
            Total = 725479.01m,
            AutorizacionTipo = "CAE",
            AutorizacionCodigo = "86395381748514",
            AutorizacionVencimiento = new DateOnly(2026, 10, 10)
        };
        resultado.Lectura.Should().BeEquivalentTo(esperado);
    }

    [Fact]
    public async Task Receptor_con_7_u_8_digitos_es_DNI()
    {
        _ollamaClient.Generar(Arg.Any<string>(), Arg.Any<string>()).Returns("""{"receptor_documento": "12.345.678"}""");
        var service = CrearService();

        var resultado = await service.Leer("texto");

        resultado.Lectura!.ReceptorNroDoc.Should().Be("12345678");
        resultado.Lectura.ReceptorTipoDoc.Should().Be(96);
    }

    [Fact]
    public async Task Manda_el_prompt_con_el_texto_cortado_a_7000_caracteres_y_el_schema()
    {
        _ollamaClient.Generar(Arg.Any<string>(), Arg.Any<string>()).Returns("{}");
        var service = CrearService();
        var textoLargo = new string('x', 7000) + "SOBRANTE";

        await service.Leer(textoLargo);

        await _ollamaClient.Received(1).Generar(
            Arg.Is<string>(prompt => prompt.EndsWith(new string('x', 7000)) && !prompt.Contains("SOBRANTE") && prompt.StartsWith("Sos un extractor")),
            PromptFactura.SchemaJson);
    }

    [Fact]
    public async Task Si_el_cliente_falla_devuelve_lectura_null_y_error()
    {
        _ollamaClient.Generar(Arg.Any<string>(), Arg.Any<string>()).Returns<string?>(_ => throw new HttpRequestException("Connection refused"));
        var service = CrearService();

        var resultado = await service.Leer("texto");

        resultado.Lectura.Should().BeNull();
        resultado.Error.Should().Be("IA no disponible, solo se usó lectura de texto: Connection refused");
    }

    [Fact]
    public async Task Si_la_respuesta_no_es_JSON_devuelve_lectura_null_y_error()
    {
        _ollamaClient.Generar(Arg.Any<string>(), Arg.Any<string>()).Returns("esto no es json");
        var service = CrearService();

        var resultado = await service.Leer("texto");

        resultado.Lectura.Should().BeNull();
        resultado.Error.Should().StartWith("IA no disponible, solo se usó lectura de texto: ");
    }

    [Fact]
    public async Task Si_la_IA_esta_deshabilitada_no_llama_al_cliente()
    {
        var service = CrearService(iaHabilitada: false);

        var resultado = await service.Leer("texto");

        resultado.Should().Be(new ResultadoLecturaIa(null, null));
        await _ollamaClient.DidNotReceiveWithAnyArgs().Generar(default!, default!);
    }
}
