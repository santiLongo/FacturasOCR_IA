using FacturaExtractor.Application.ExtraerFactura;
using FacturaExtractor.Application.Modelos;
using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Api;

public static class ExtraerEndpoint
{
    private const long TamanioMaximoBytes = 10 * 1024 * 1024;

    public static async Task<IResult> Extraer(
        IFormFile? file,
        DetectarTipoArchivoService detectarTipoArchivoService,
        ExtraerFacturaHandler handler,
        ILogger<ExtraerFacturaHandler> logger)
    {
        if (file is null)
        {
            return Error(StatusCodes.Status400BadRequest, "Falta el archivo en el campo 'file'");
        }

        var archivo = await LeerArchivo(file);

        var tipoArchivo = detectarTipoArchivoService.Detectar(archivo);
        var esSoportado = tipoArchivo != TipoArchivo.NoSoportado;
        if (!esSoportado)
        {
            return Error(StatusCodes.Status400BadRequest, "Formatos: PDF, JPG, PNG, TIFF");
        }

        var superaTamanio = archivo.LongLength > TamanioMaximoBytes;
        if (superaTamanio)
        {
            return Error(StatusCodes.Status413PayloadTooLarge, "Máx 10 MB");
        }

        try
        {
            var command = new ExtraerFacturaCommand(archivo);
            var response = await handler.Handle(command);
            return Results.Ok(response);
        }
        catch (Exception excepcion)
        {
            logger.LogWarning(excepcion, "No se pudo procesar el archivo {NombreArchivo}", file.FileName);
            return Error(StatusCodes.Status422UnprocessableEntity, $"No se pudo procesar: {excepcion.Message}");
        }
    }

    private static async Task<byte[]> LeerArchivo(IFormFile file)
    {
        using var memoria = new MemoryStream();
        await file.CopyToAsync(memoria);
        var bytes = memoria.ToArray();
        return bytes;
    }

    private static IResult Error(int estado, string detalle)
    {
        var resultado = Results.Json(new { detalle }, statusCode: estado);
        return resultado;
    }
}
