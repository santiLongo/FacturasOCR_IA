using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FacturaExtractor.Api;

public static class ConfiguracionJson
{
    public static void Aplicar(JsonSerializerOptions opciones)
    {
        opciones.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        opciones.DefaultIgnoreCondition = JsonIgnoreCondition.Never;

        // La respuesta es JSON para otro backend, no HTML: se dejan los acentos sin escapar ("DÍAS", no "DÍAS").
        opciones.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    }
}
