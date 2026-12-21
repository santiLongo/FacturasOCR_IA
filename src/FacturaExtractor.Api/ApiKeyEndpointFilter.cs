using System.Security.Cryptography;
using System.Text;
using FacturaExtractor.Application.Modelos.Opciones;
using Microsoft.Extensions.Options;

namespace FacturaExtractor.Api;

public class ApiKeyEndpointFilter : IEndpointFilter
{
    private const string HeaderApiKey = "x-api-key";

    private readonly FacturaExtractorOptions _opciones;

    public ApiKeyEndpointFilter(IOptions<FacturaExtractorOptions> opciones)
    {
        _opciones = opciones.Value;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var apiKeyConfigurada = _opciones.ApiKey;
        var hayQueValidar = !string.IsNullOrEmpty(apiKeyConfigurada);
        if (!hayQueValidar)
        {
            return await next(context);
        }

        var apiKeyRecibida = context.HttpContext.Request.Headers[HeaderApiKey].ToString();
        var esValida = SonIguales(apiKeyRecibida, apiKeyConfigurada);
        if (!esValida)
        {
            return Results.Json(new { detalle = "API key inválida" }, statusCode: StatusCodes.Status401Unauthorized);
        }

        return await next(context);
    }

    // Comparación en tiempo constante para no filtrar la key por diferencias de tiempo de respuesta.
    private static bool SonIguales(string recibida, string configurada)
    {
        var bytesRecibida = Encoding.UTF8.GetBytes(recibida);
        var bytesConfigurada = Encoding.UTF8.GetBytes(configurada);
        var sonIguales = CryptographicOperations.FixedTimeEquals(bytesRecibida, bytesConfigurada);
        return sonIguales;
    }
}
