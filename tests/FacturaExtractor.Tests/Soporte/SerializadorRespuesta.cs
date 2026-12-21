using System.Text.Json;
using System.Text.Json.Nodes;
using FacturaExtractor.Api;

namespace FacturaExtractor.Tests.Soporte;

public static class SerializadorRespuesta
{
    public static JsonNode Serializar<T>(T respuesta)
    {
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        ConfiguracionJson.Aplicar(opciones);
        var json = JsonSerializer.Serialize(respuesta, opciones);
        var nodo = JsonNode.Parse(json)!;
        return nodo;
    }
}
