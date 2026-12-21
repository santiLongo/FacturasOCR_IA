using FacturaExtractor.Application.Abstracciones;
using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Application.ObtenerTexto;

public class ObtenerTextoPdfStrategy : IObtenerTextoStrategy
{
    // Con menos caracteres visibles que esto, el PDF se considera un escaneo sin capa de texto.
    private const int MinimoCaracteresDeTexto = 80;

    private readonly IPdfTextoExtractor _pdfTextoExtractor;
    private readonly IPdfRenderizador _pdfRenderizador;
    private readonly LeerImagenConOcrService _leerImagenConOcrService;

    public ObtenerTextoPdfStrategy(
        IPdfTextoExtractor pdfTextoExtractor,
        IPdfRenderizador pdfRenderizador,
        LeerImagenConOcrService leerImagenConOcrService)
    {
        _pdfTextoExtractor = pdfTextoExtractor;
        _pdfRenderizador = pdfRenderizador;
        _leerImagenConOcrService = leerImagenConOcrService;
    }

    public async Task<string> ObtenerTexto(byte[] archivo)
    {
        var textoDelPdf = await _pdfTextoExtractor.ExtraerTexto(archivo);
        var caracteresVisibles = textoDelPdf.Count(EsVisible);
        var tieneTexto = caracteresVisibles >= MinimoCaracteresDeTexto;
        if (tieneTexto)
        {
            return textoDelPdf;
        }

        var paginas = await _pdfRenderizador.RenderizarPaginas(archivo);
        var textosPorPagina = new List<string>();
        foreach (var pagina in paginas)
        {
            var textoPagina = await _leerImagenConOcrService.Leer(pagina);
            textosPorPagina.Add(textoPagina);
        }

        var textoCompleto = string.Join("\n", textosPorPagina);
        return textoCompleto;
    }

    private static bool EsVisible(char caracter)
    {
        var esEspacio = char.IsWhiteSpace(caracter);
        return !esEspacio;
    }
}
