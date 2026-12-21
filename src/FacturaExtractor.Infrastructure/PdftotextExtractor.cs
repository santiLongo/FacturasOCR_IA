using System.Globalization;
using FacturaExtractor.Application.Abstracciones;
using FacturaExtractor.Application.Modelos.Opciones;
using Microsoft.Extensions.Options;

namespace FacturaExtractor.Infrastructure;

public class PdftotextExtractor : IPdfTextoExtractor
{
    private const string Ejecutable = "pdftotext";

    private readonly ProcesoExternoRunner _procesoExternoRunner;
    private readonly FacturaExtractorOptions _opciones;

    public PdftotextExtractor(ProcesoExternoRunner procesoExternoRunner, IOptions<FacturaExtractorOptions> opciones)
    {
        _procesoExternoRunner = procesoExternoRunner;
        _opciones = opciones.Value;
    }

    public async Task<string> ExtraerTexto(byte[] pdf)
    {
        var ultimaPagina = _opciones.MaxPaginas.ToString(CultureInfo.InvariantCulture);
        var argumentos = new[] { "-layout", "-l", ultimaPagina, "-", "-" };
        var texto = await _procesoExternoRunner.EjecutarYLeerTexto(Ejecutable, argumentos, pdf);
        return texto;
    }
}
