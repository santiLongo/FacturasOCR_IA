using System.Globalization;
using FacturaExtractor.Application.Abstracciones;
using FacturaExtractor.Application.Modelos.Opciones;
using Microsoft.Extensions.Options;

namespace FacturaExtractor.Infrastructure;

public class PdftoppmRenderizador : IPdfRenderizador
{
    private const string Ejecutable = "pdftoppm";
    private const string PrefijoPagina = "pagina";

    private readonly ProcesoExternoRunner _procesoExternoRunner;
    private readonly FacturaExtractorOptions _opciones;

    public PdftoppmRenderizador(ProcesoExternoRunner procesoExternoRunner, IOptions<FacturaExtractorOptions> opciones)
    {
        _procesoExternoRunner = procesoExternoRunner;
        _opciones = opciones.Value;
    }

    // pdftoppm escribe un PNG por página en disco, por eso se trabaja en una carpeta temporal propia.
    public async Task<List<byte[]>> RenderizarPaginas(byte[] pdf)
    {
        var nombreCarpeta = $"factura-extractor-{Guid.NewGuid():N}";
        var carpetaTemporalDelSistema = Path.GetTempPath();
        var carpetaTemporal = Path.Combine(carpetaTemporalDelSistema, nombreCarpeta);
        Directory.CreateDirectory(carpetaTemporal);
        try
        {
            var rutaPdf = Path.Combine(carpetaTemporal, "entrada.pdf");
            await File.WriteAllBytesAsync(rutaPdf, pdf);

            var ultimaPagina = _opciones.MaxPaginas.ToString(CultureInfo.InvariantCulture);
            var prefijoSalida = Path.Combine(carpetaTemporal, PrefijoPagina);
            var argumentos = new[] { "-r", "250", "-png", "-l", ultimaPagina, rutaPdf, prefijoSalida };
            await _procesoExternoRunner.Ejecutar(Ejecutable, argumentos);

            var archivosPagina = Directory.GetFiles(carpetaTemporal, PrefijoPagina + "*.png");
            Array.Sort(archivosPagina, StringComparer.Ordinal);

            var paginas = new List<byte[]>();
            foreach (var archivoPagina in archivosPagina)
            {
                var bytesPagina = await File.ReadAllBytesAsync(archivoPagina);
                paginas.Add(bytesPagina);
            }

            return paginas;
        }
        finally
        {
            Directory.Delete(carpetaTemporal, recursive: true);
        }
    }
}
