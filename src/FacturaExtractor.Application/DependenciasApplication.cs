using FacturaExtractor.Application.ExtraerFactura;
using FacturaExtractor.Application.LeerConIa;
using FacturaExtractor.Application.LeerConRegex;
using FacturaExtractor.Application.ObtenerTexto;
using FacturaExtractor.Application.Servicios;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FacturaExtractor.Application;

public static class DependenciasApplication
{
    public static IServiceCollection AddFacturaExtractorApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddTransient<ValidarCuitService>();
        services.AddTransient<ParsearImporteService>();
        services.AddTransient<ParsearFechaService>();
        services.AddTransient<DetectarTipoArchivoService>();
        services.AddTransient<LeerImagenConOcrService>();
        services.AddTransient<CruzarLecturasService>();
        services.AddTransient<ValidarFacturaService>();

        services.AddTransient<ObtenerTextoPdfStrategy>();
        services.AddTransient<ObtenerTextoImagenStrategy>();
        services.AddTransient<ObtenerTextoResolver>();

        services.AddTransient<LeerAutorizacionService>();
        services.AddTransient<LeerComprobanteService>();
        services.AddTransient<LeerDocumentosService>();
        services.AddTransient<LeerImportesService>();
        services.AddTransient<LeerFacturaConRegexService>();

        services.AddTransient<LeerFacturaConIaService>();

        services.AddTransient<ExtraerFacturaHandler>();

        return services;
    }
}
