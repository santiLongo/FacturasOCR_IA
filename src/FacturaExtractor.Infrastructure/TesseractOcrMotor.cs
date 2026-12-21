using FacturaExtractor.Application.Abstracciones;

namespace FacturaExtractor.Infrastructure;

public class TesseractOcrMotor : IOcrMotor
{
    private const string Ejecutable = "tesseract";

    private readonly ProcesoExternoRunner _procesoExternoRunner;

    public TesseractOcrMotor(ProcesoExternoRunner procesoExternoRunner)
    {
        _procesoExternoRunner = procesoExternoRunner;
    }

    public async Task<string> LeerTexto(byte[] imagen)
    {
        var argumentos = new[]
        {
            "stdin",
            "stdout",
            "-l", "spa",
            "--psm", "6",
            "-c", "preserve_interword_spaces=1"
        };
        var texto = await _procesoExternoRunner.EjecutarYLeerTexto(Ejecutable, argumentos, imagen);
        return texto;
    }
}
