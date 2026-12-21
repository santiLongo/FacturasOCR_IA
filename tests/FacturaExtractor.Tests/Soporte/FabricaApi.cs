using FacturaExtractor.Application.Abstracciones;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FacturaExtractor.Tests.Soporte;

public class FabricaApi : WebApplicationFactory<Program>
{
    private readonly Dictionary<string, string?> _configuracion;
    private readonly bool _usarBinariosReales;

    public FabricaApi(Dictionary<string, string?> configuracion, bool usarBinariosReales = false)
    {
        _configuracion = configuracion;
        _usarBinariosReales = usarBinariosReales;
    }

    public IPdfTextoExtractor PdfTextoExtractor { get; } = Substitute.For<IPdfTextoExtractor>();
    public IPdfRenderizador PdfRenderizador { get; } = Substitute.For<IPdfRenderizador>();
    public IImagenPreprocesador ImagenPreprocesador { get; } = Substitute.For<IImagenPreprocesador>();
    public IOcrMotor OcrMotor { get; } = Substitute.For<IOcrMotor>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(AgregarConfiguracion);
        if (_usarBinariosReales)
        {
            return;
        }

        builder.ConfigureTestServices(ReemplazarBinarios);
    }

    private void AgregarConfiguracion(IConfigurationBuilder configuracion)
    {
        configuracion.AddInMemoryCollection(_configuracion);
    }

    private void ReemplazarBinarios(IServiceCollection services)
    {
        services.AddSingleton(PdfTextoExtractor);
        services.AddSingleton(PdfRenderizador);
        services.AddSingleton(ImagenPreprocesador);
        services.AddSingleton(OcrMotor);
    }
}
