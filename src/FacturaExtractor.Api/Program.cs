using FacturaExtractor.Api;
using FacturaExtractor.Application;
using FacturaExtractor.Application.Modelos.Opciones;
using FacturaExtractor.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var seccionOpciones = builder.Configuration.GetSection(FacturaExtractorOptions.Seccion);
builder.Services.Configure<FacturaExtractorOptions>(seccionOpciones);
builder.Services.ConfigureHttpJsonOptions(opciones => ConfiguracionJson.Aplicar(opciones.SerializerOptions));

builder.Services.AddFacturaExtractorApplication();
builder.Services.AddFacturaExtractorInfrastructure();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { ok = true }));

// Sin antiforgery: es una API para otro backend, autenticada con x-api-key, no un formulario de navegador.
app.MapPost("/extraer", ExtraerEndpoint.Extraer)
    .AddEndpointFilter<ApiKeyEndpointFilter>()
    .DisableAntiforgery();

app.Run();

public partial class Program;
