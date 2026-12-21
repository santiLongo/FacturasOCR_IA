using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using FacturaExtractor.Application.Modelos.Opciones;
using FacturaExtractor.Infrastructure;
using Microsoft.Extensions.Options;

namespace FacturaExtractor.Tests.Infrastructure;

public class OllamaClientTests
{
    private sealed class HandlerFalso : HttpMessageHandler
    {
        private readonly HttpStatusCode _estado;
        private readonly string _respuesta;

        public HandlerFalso(HttpStatusCode estado, string respuesta)
        {
            _estado = estado;
            _respuesta = respuesta;
        }

        public HttpRequestMessage? Pedido { get; private set; }
        public string? CuerpoPedido { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Pedido = request;
            CuerpoPedido = await request.Content!.ReadAsStringAsync(cancellationToken);
            var respuesta = new HttpResponseMessage(_estado)
            {
                Content = new StringContent(_respuesta, Encoding.UTF8, "application/json")
            };
            return respuesta;
        }
    }

    private static OllamaClient CrearCliente(HandlerFalso handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://ollama:11434/") };
        var opciones = new FacturaExtractorOptions { Ollama = new OllamaOptions { Modelo = "qwen2.5:3b" } };
        var cliente = new OllamaClient(httpClient, Options.Create(opciones));
        return cliente;
    }

    [Fact]
    public async Task Hace_POST_a_api_generate_con_el_body_esperado()
    {
        var handler = new HandlerFalso(HttpStatusCode.OK, """{"response": "{}"}""");
        var cliente = CrearCliente(handler);

        await cliente.Generar("el prompt", """{"type": "object"}""");

        handler.Pedido!.Method.Should().Be(HttpMethod.Post);
        handler.Pedido.RequestUri.Should().Be(new Uri("http://ollama:11434/api/generate"));
        var cuerpo = JsonNode.Parse(handler.CuerpoPedido!)!;
        var esperado = JsonNode.Parse("""
            {
              "model": "qwen2.5:3b",
              "prompt": "el prompt",
              "format": {"type": "object"},
              "stream": false,
              "keep_alive": "5m",
              "options": {"temperature": 0, "num_ctx": 4096}
            }
            """);
        JsonNode.DeepEquals(cuerpo, esperado).Should().BeTrue(cuerpo.ToJsonString());
    }

    [Fact]
    public async Task Devuelve_el_campo_response()
    {
        var handler = new HandlerFalso(HttpStatusCode.OK, """{"model": "x", "response": "{\"numero\": 1}", "done": true}""");
        var cliente = CrearCliente(handler);

        var respuesta = await cliente.Generar("p", "{}");

        respuesta.Should().Be("""{"numero": 1}""");
    }

    [Fact]
    public async Task Si_el_servidor_devuelve_error_lanza_excepcion()
    {
        var handler = new HandlerFalso(HttpStatusCode.InternalServerError, """{"error": "model not found"}""");
        var cliente = CrearCliente(handler);

        var generar = () => cliente.Generar("p", "{}");

        await generar.Should().ThrowAsync<HttpRequestException>();
    }
}
