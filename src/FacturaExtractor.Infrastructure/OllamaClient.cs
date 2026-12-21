using System.Text;
using System.Text.Json.Nodes;
using FacturaExtractor.Application.Abstracciones;
using FacturaExtractor.Application.Modelos.Opciones;
using Microsoft.Extensions.Options;

namespace FacturaExtractor.Infrastructure;

public class OllamaClient : IOllamaClient
{
    private const string RutaGenerate = "api/generate";

    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _opciones;

    public OllamaClient(HttpClient httpClient, IOptions<FacturaExtractorOptions> opciones)
    {
        _httpClient = httpClient;
        _opciones = opciones.Value.Ollama;
    }

    public async Task<string?> Generar(string prompt, string schemaJson)
    {
        var schema = JsonNode.Parse(schemaJson);
        var opcionesModelo = new JsonObject
        {
            ["temperature"] = 0,
            ["num_ctx"] = 4096
        };
        var cuerpo = new JsonObject
        {
            ["model"] = _opciones.Modelo,
            ["prompt"] = prompt,
            ["format"] = schema,
            ["stream"] = false,
            ["keep_alive"] = "5m",
            ["options"] = opcionesModelo
        };

        var cuerpoJson = cuerpo.ToJsonString();
        using var contenido = new StringContent(cuerpoJson, Encoding.UTF8, "application/json");
        using var respuesta = await _httpClient.PostAsync(RutaGenerate, contenido);
        respuesta.EnsureSuccessStatusCode();

        var respuestaJson = await respuesta.Content.ReadAsStringAsync();
        var respuestaNodo = JsonNode.Parse(respuestaJson);
        var campoResponse = respuestaNodo?["response"];
        var textoGenerado = campoResponse?.GetValue<string>();
        return textoGenerado;
    }
}
