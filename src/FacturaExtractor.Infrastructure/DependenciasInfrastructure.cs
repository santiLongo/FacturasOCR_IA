using FacturaExtractor.Application.Abstracciones;
using FacturaExtractor.Application.Modelos.Opciones;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FacturaExtractor.Infrastructure;

public static class DependenciasInfrastructure
{
    public static IServiceCollection AddFacturaExtractorInfrastructure(this IServiceCollection services)
    {
        services.AddTransient<ProcesoExternoRunner>();
        services.AddTransient<IPdfTextoExtractor, PdftotextExtractor>();
        services.AddTransient<IPdfRenderizador, PdftoppmRenderizador>();
        services.AddTransient<IImagenPreprocesador, ImageMagickPreprocesador>();
        services.AddTransient<IOcrMotor, TesseractOcrMotor>();

        services.AddHttpClient<IOllamaClient, OllamaClient>(ConfigurarClienteOllama);

        return services;
    }

    private static void ConfigurarClienteOllama(IServiceProvider serviceProvider, HttpClient httpClient)
    {
        var opciones = serviceProvider.GetRequiredService<IOptions<FacturaExtractorOptions>>();
        var ollama = opciones.Value.Ollama;

        // Con la barra final, "api/generate" se resuelve relativo a la URL base aunque tenga un path.
        var urlBase = ollama.Url.TrimEnd('/') + "/";
        httpClient.BaseAddress = new Uri(urlBase);
        httpClient.Timeout = TimeSpan.FromSeconds(ollama.TimeoutSegundos);
    }
}
