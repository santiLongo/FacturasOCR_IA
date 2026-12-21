using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using FacturaExtractor.Tests.Soporte;
using Xunit.Abstractions;

namespace FacturaExtractor.Tests.Integracion;

[Trait("Categoria", "Integracion")]
public class PipelineCompletoTests : IDisposable
{
    private readonly FabricaApi _fabrica;
    private readonly ITestOutputHelper _salida;

    public PipelineCompletoTests(ITestOutputHelper salida)
    {
        _salida = salida;
        var configuracion = new Dictionary<string, string?>
        {
            ["FacturaExtractor:ApiKey"] = "",
            ["FacturaExtractor:Ollama:Habilitado"] = "false"
        };
        _fabrica = new FabricaApi(configuracion, usarBinariosReales: true);
    }

    public void Dispose()
    {
        _fabrica.Dispose();
    }

    [IntegracionTheory]
    [InlineData("factura_a_electronica.pdf", "factura_a_electronica.esperado.json")]
    [InlineData("factura_a_foto.jpg", "factura_a_foto.esperado.json")]
    [InlineData("factura_a_foto_cortada.jpg", "factura_a_foto_cortada.esperado.json")]
    public async Task El_pipeline_completo_devuelve_la_respuesta_esperada(string archivo, string respuestaEsperada)
    {
        var cliente = _fabrica.CreateClient();
        var bytes = Fixtures.LeerBytes(archivo);
        var contenidoArchivo = new ByteArrayContent(bytes);
        contenidoArchivo.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        var formulario = new MultipartFormDataContent { { contenidoArchivo, "file", archivo } };

        var respuesta = await cliente.PostAsync("/extraer", formulario);

        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        _salida.WriteLine(cuerpo);
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = JsonNode.Parse(cuerpo);
        var esperado = JsonNode.Parse(Fixtures.LeerTexto(respuestaEsperada));
        var diferencias = ComparadorJson.Diferencias(esperado, json);
        diferencias.Should().BeEmpty();
    }
}
