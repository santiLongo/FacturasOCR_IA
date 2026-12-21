using System.Text.Json.Nodes;
using FacturaExtractor.Application;
using FacturaExtractor.Application.Abstracciones;
using FacturaExtractor.Application.ExtraerFactura;
using FacturaExtractor.Application.Modelos.Opciones;
using FacturaExtractor.Tests.Soporte;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace FacturaExtractor.Tests.ExtraerFactura;

public class ExtraerFacturaHandlerTests
{
    private static readonly DateTimeOffset Hoy = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private readonly IPdfTextoExtractor _pdfTextoExtractor = Substitute.For<IPdfTextoExtractor>();
    private readonly IPdfRenderizador _pdfRenderizador = Substitute.For<IPdfRenderizador>();
    private readonly IImagenPreprocesador _imagenPreprocesador = Substitute.For<IImagenPreprocesador>();
    private readonly IOcrMotor _ocrMotor = Substitute.For<IOcrMotor>();
    private readonly IOllamaClient _ollamaClient = Substitute.For<IOllamaClient>();

    public ExtraerFacturaHandlerTests()
    {
        _imagenPreprocesador.Preprocesar(Arg.Any<byte[]>()).Returns(llamada => llamada.Arg<byte[]>());
        _pdfRenderizador.RenderizarPaginas(Arg.Any<byte[]>()).Returns(new List<byte[]>());
    }

    private ExtraerFacturaHandler CrearHandler(bool iaHabilitada)
    {
        var opciones = new FacturaExtractorOptions { Ollama = new OllamaOptions { Habilitado = iaHabilitada } };

        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(Hoy));
        services.AddFacturaExtractorApplication();
        services.AddSingleton(Options.Create(opciones));
        services.AddSingleton(_pdfTextoExtractor);
        services.AddSingleton(_pdfRenderizador);
        services.AddSingleton(_imagenPreprocesador);
        services.AddSingleton(_ocrMotor);
        services.AddSingleton(_ollamaClient);

        var proveedor = services.BuildServiceProvider();
        var handler = proveedor.GetRequiredService<ExtraerFacturaHandler>();
        return handler;
    }

    private void TextoDelArchivoEs(string texto)
    {
        _pdfTextoExtractor.ExtraerTexto(Arg.Any<byte[]>()).Returns(texto);
        _ocrMotor.LeerTexto(Arg.Any<byte[]>()).Returns(texto);
    }

    [Theory]
    [InlineData("factura_a_electronica.pdf", "factura_a_electronica.layout.txt", "factura_a_electronica.esperado.json")]
    [InlineData("factura_a_foto.jpg", "factura_a_foto.ocr.txt", "factura_a_foto.esperado.json")]
    [InlineData("factura_a_foto_cortada.jpg", "factura_a_foto_cortada.ocr.txt", "factura_a_foto_cortada.esperado.json")]
    public async Task La_respuesta_coincide_con_la_esperada_del_fixture(string archivo, string textoExtraido, string respuestaEsperada)
    {
        var texto = Fixtures.LeerTexto(textoExtraido);
        TextoDelArchivoEs(texto);
        var handler = CrearHandler(iaHabilitada: false);
        var bytes = Fixtures.LeerBytes(archivo);

        var respuesta = await handler.Handle(new ExtraerFacturaCommand(bytes));

        var json = SerializadorRespuesta.Serializar(respuesta);
        var esperado = JsonNode.Parse(Fixtures.LeerTexto(respuestaEsperada));
        var diferencias = ComparadorJson.Diferencias(esperado, json);
        diferencias.Should().BeEmpty();
    }

    [Fact]
    public async Task Si_la_IA_lee_otro_cuit_de_emisor_invalido_se_usa_el_del_texto_con_warning()
    {
        TextoDelArchivoEs(Fixtures.LeerTexto("factura_a_electronica.layout.txt"));
        _ollamaClient.Generar(Arg.Any<string>(), Arg.Any<string>()).Returns("""{"emisor_cuit": "30627062491"}""");
        var handler = CrearHandler(iaHabilitada: true);
        var bytes = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await handler.Handle(new ExtraerFacturaCommand(bytes));

        respuesta.Data.EmisorCuit.Should().Be("30627062490");
        respuesta.Warnings.Should().ContainKey("emisorCuit")
            .WhoseValue.Should().Be("Lecturas distintas: texto=30627062490, IA=30627062491. Se usó texto.");
        respuesta.Errors.Should().BeEmpty();
    }

    [Fact]
    public async Task Si_la_IA_falla_agrega_el_warning_ia_y_sigue_con_el_texto()
    {
        TextoDelArchivoEs(Fixtures.LeerTexto("factura_a_electronica.layout.txt"));
        _ollamaClient.Generar(Arg.Any<string>(), Arg.Any<string>()).Returns<string?>(_ => throw new TaskCanceledException("timeout"));
        var handler = CrearHandler(iaHabilitada: true);
        var bytes = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await handler.Handle(new ExtraerFacturaCommand(bytes));

        respuesta.Data.Total.Should().Be(725479.01m);
        respuesta.Warnings.Should().Equal(new Dictionary<string, string>
        {
            ["_ia"] = "IA no disponible, solo se usó lectura de texto: timeout"
        });
    }

    [Fact]
    public async Task Los_warnings_del_cruce_se_quitan_si_la_clave_tiene_error()
    {
        var layout = Fixtures.LeerTexto("factura_a_electronica.layout.txt");
        var textoConTotalNegativo = layout.Replace("$         725.479,01", "-725.479,01");
        TextoDelArchivoEs(textoConTotalNegativo);
        _ollamaClient.Generar(Arg.Any<string>(), Arg.Any<string>()).Returns("""{"total": -50}""");
        var handler = CrearHandler(iaHabilitada: true);
        var bytes = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await handler.Handle(new ExtraerFacturaCommand(bytes));

        respuesta.Errors.Should().ContainKey("total").WhoseValue.Should().Be("Total inválido: -725479.01");
        respuesta.Warnings.Should().NotContainKey("total");
    }

    [Fact]
    public async Task El_warning_de_suma_de_importes_no_pisa_el_warning_del_cruce_en_total()
    {
        var layout = Fixtures.LeerTexto("factura_a_electronica.layout.txt");
        var textoConIvaQueNoCuadra = layout.Replace("125.909,58", "125.000,00");
        TextoDelArchivoEs(textoConIvaQueNoCuadra);
        _ollamaClient.Generar(Arg.Any<string>(), Arg.Any<string>()).Returns("""{"total": 1000}""");
        var handler = CrearHandler(iaHabilitada: true);
        var bytes = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await handler.Handle(new ExtraerFacturaCommand(bytes));

        respuesta.Warnings.Should().ContainKey("total")
            .WhoseValue.Should().Be("Lecturas distintas: texto=725479.01, IA=1000. Se usó texto.");
    }

    [Fact]
    public async Task Los_warnings_de_validacion_se_suman_a_los_del_cruce()
    {
        var layout = Fixtures.LeerTexto("factura_a_electronica.layout.txt");
        var textoConIvaQueNoCuadra = layout.Replace("125.909,58", "125.000,00");
        TextoDelArchivoEs(textoConIvaQueNoCuadra);
        _ollamaClient.Generar(Arg.Any<string>(), Arg.Any<string>()).Returns("""{"numero": 9999}""");
        var handler = CrearHandler(iaHabilitada: true);
        var bytes = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await handler.Handle(new ExtraerFacturaCommand(bytes));

        respuesta.Warnings.Should().Equal(new Dictionary<string, string>
        {
            ["numero"] = "Lecturas distintas: texto=8027, IA=9999. Se usó texto.",
            ["total"] = "No cuadra: suma de importes 724569.43 vs total 725479.01"
        });
    }
}
