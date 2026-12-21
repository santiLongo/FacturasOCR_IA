using FacturaExtractor.Application.LeerConIa;
using FacturaExtractor.Application.LeerConRegex;
using FacturaExtractor.Application.ObtenerTexto;
using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Application.ExtraerFactura;

public class ExtraerFacturaHandler
{
    private const string ClaveWarningIa = "_ia";
    private const string ClaveTotal = "total";

    private readonly DetectarTipoArchivoService _detectarTipoArchivoService;
    private readonly ObtenerTextoResolver _obtenerTextoResolver;
    private readonly LeerFacturaConRegexService _leerFacturaConRegexService;
    private readonly LeerFacturaConIaService _leerFacturaConIaService;
    private readonly CruzarLecturasService _cruzarLecturasService;
    private readonly ValidarFacturaService _validarFacturaService;

    public ExtraerFacturaHandler(
        DetectarTipoArchivoService detectarTipoArchivoService,
        ObtenerTextoResolver obtenerTextoResolver,
        LeerFacturaConRegexService leerFacturaConRegexService,
        LeerFacturaConIaService leerFacturaConIaService,
        CruzarLecturasService cruzarLecturasService,
        ValidarFacturaService validarFacturaService)
    {
        _detectarTipoArchivoService = detectarTipoArchivoService;
        _obtenerTextoResolver = obtenerTextoResolver;
        _leerFacturaConRegexService = leerFacturaConRegexService;
        _leerFacturaConIaService = leerFacturaConIaService;
        _cruzarLecturasService = cruzarLecturasService;
        _validarFacturaService = validarFacturaService;
    }

    public async Task<ExtraerFacturaResponse> Handle(ExtraerFacturaCommand command)
    {
        var tipoArchivo = _detectarTipoArchivoService.Detectar(command.Archivo);
        var strategy = _obtenerTextoResolver.Resolver(tipoArchivo);
        var texto = await strategy.ObtenerTexto(command.Archivo);

        var lecturaRegex = _leerFacturaConRegexService.Leer(texto);
        var resultadoIa = await _leerFacturaConIaService.Leer(texto);

        var cruce = _cruzarLecturasService.Cruzar(lecturaRegex, resultadoIa.Lectura);
        var validacion = _validarFacturaService.Validar(cruce.Data, lecturaRegex, resultadoIa.Lectura);

        var warnings = CombinarWarnings(cruce.Warnings, validacion.Warnings);
        var iaFallo = resultadoIa.Error is not null;
        if (iaFallo)
        {
            warnings[ClaveWarningIa] = resultadoIa.Error!;
        }

        foreach (var claveConError in validacion.Errors.Keys)
        {
            warnings.Remove(claveConError);
        }

        var response = new ExtraerFacturaResponse(cruce.Data, warnings, validacion.Errors);
        return response;
    }

    // La validación pisa los warnings del cruce, salvo en "total": ahí la discrepancia texto/IA
    // es más útil que el aviso de que la suma no cuadra.
    private static Dictionary<string, string> CombinarWarnings(
        Dictionary<string, string> warningsCruce,
        Dictionary<string, string> warningsValidacion)
    {
        var warnings = new Dictionary<string, string>(warningsCruce);
        foreach (var (clave, mensaje) in warningsValidacion)
        {
            var esTotalYaInformado = clave == ClaveTotal && warnings.ContainsKey(ClaveTotal);
            if (esTotalYaInformado)
            {
                continue;
            }

            warnings[clave] = mensaje;
        }

        return warnings;
    }
}
