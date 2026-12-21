using System.Text.Json;
using System.Text.Json.Nodes;

namespace FacturaExtractor.Tests.Soporte;

// Compara JSON por contenido: los números por valor (21.0 == 21.00).
public static class ComparadorJson
{
    public static List<string> Diferencias(JsonNode? esperado, JsonNode? actual, string ruta = "$")
    {
        var diferencias = new List<string>();
        Comparar(esperado, actual, ruta, diferencias);
        return diferencias;
    }

    private static void Comparar(JsonNode? esperado, JsonNode? actual, string ruta, List<string> diferencias)
    {
        if (esperado is null && actual is null)
        {
            return;
        }

        if (esperado is null || actual is null)
        {
            var textoEsperado = esperado?.ToJsonString() ?? "null";
            var textoActual = actual?.ToJsonString() ?? "null";
            diferencias.Add($"{ruta}: esperado {textoEsperado}, actual {textoActual}");
            return;
        }

        if (esperado is JsonObject objetoEsperado && actual is JsonObject objetoActual)
        {
            var clavesEsperadas = objetoEsperado.Select(Clave).ToList();
            var clavesActuales = objetoActual.Select(Clave).ToList();
            var claves = clavesEsperadas.Union(clavesActuales).ToList();
            foreach (var clave in claves)
            {
                var existeEnEsperado = objetoEsperado.ContainsKey(clave);
                var existeEnActual = objetoActual.ContainsKey(clave);
                if (!existeEnEsperado || !existeEnActual)
                {
                    diferencias.Add($"{ruta}.{clave}: está en esperado={existeEnEsperado}, en actual={existeEnActual}");
                    continue;
                }

                Comparar(objetoEsperado[clave], objetoActual[clave], $"{ruta}.{clave}", diferencias);
            }

            return;
        }

        if (esperado is JsonArray arrayEsperado && actual is JsonArray arrayActual)
        {
            if (arrayEsperado.Count != arrayActual.Count)
            {
                diferencias.Add($"{ruta}: esperado {arrayEsperado.Count} elementos, actual {arrayActual.Count}");
                return;
            }

            for (var i = 0; i < arrayEsperado.Count; i++)
            {
                Comparar(arrayEsperado[i], arrayActual[i], $"{ruta}[{i}]", diferencias);
            }

            return;
        }

        var ambosSonNumeros = esperado.GetValueKind() == JsonValueKind.Number && actual.GetValueKind() == JsonValueKind.Number;
        if (ambosSonNumeros)
        {
            var numeroEsperado = esperado.GetValue<decimal>();
            var numeroActual = actual.GetValue<decimal>();
            if (numeroEsperado != numeroActual)
            {
                diferencias.Add($"{ruta}: esperado {numeroEsperado}, actual {numeroActual}");
            }

            return;
        }

        var jsonEsperado = esperado.ToJsonString();
        var jsonActual = actual.ToJsonString();
        if (jsonEsperado != jsonActual)
        {
            diferencias.Add($"{ruta}: esperado {jsonEsperado}, actual {jsonActual}");
        }
    }

    private static string Clave(KeyValuePair<string, JsonNode?> propiedad)
    {
        return propiedad.Key;
    }
}
