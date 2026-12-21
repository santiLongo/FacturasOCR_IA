using FacturaExtractor.Application.Modelos;

namespace FacturaExtractor.Application.Servicios;

public class DetectarTipoArchivoService
{
    private static readonly byte[] FirmaPdf = { 0x25, 0x50, 0x44, 0x46 };
    private static readonly byte[] FirmaJpg = { 0xFF, 0xD8, 0xFF };
    private static readonly byte[] FirmaPng = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly byte[] FirmaTiffLittleEndian = { 0x49, 0x49, 0x2A, 0x00 };
    private static readonly byte[] FirmaTiffBigEndian = { 0x4D, 0x4D, 0x00, 0x2A };

    private static readonly byte[][] FirmasDeImagen = { FirmaJpg, FirmaPng, FirmaTiffLittleEndian, FirmaTiffBigEndian };

    public TipoArchivo Detectar(byte[] archivo)
    {
        var esPdf = EmpiezaCon(archivo, FirmaPdf);
        if (esPdf)
        {
            return TipoArchivo.Pdf;
        }

        foreach (var firma in FirmasDeImagen)
        {
            var esImagen = EmpiezaCon(archivo, firma);
            if (esImagen)
            {
                return TipoArchivo.Imagen;
            }
        }

        return TipoArchivo.NoSoportado;
    }

    private static bool EmpiezaCon(byte[] archivo, byte[] firma)
    {
        var bytesDelArchivo = archivo.AsSpan();
        var empiezaConFirma = bytesDelArchivo.StartsWith(firma);
        return empiezaConFirma;
    }
}
