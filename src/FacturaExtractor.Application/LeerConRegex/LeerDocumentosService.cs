using System.Text.RegularExpressions;
using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Application.LeerConRegex;

public class LeerDocumentosService
{
    private const int TipoDocCuit = 80;
    private const int TipoDocDni = 96;
    private const int TipoDocConsumidorFinal = 99;

    private readonly ValidarCuitService _validarCuitService;

    public LeerDocumentosService(ValidarCuitService validarCuitService)
    {
        _validarCuitService = validarCuitService;
    }

    public LecturaDocumentos Leer(string texto)
    {
        var textoNormalizado = PatronesFactura.NormalizarSaltosDeLinea(texto);

        var (cuitsEmisor, cuitsReceptor) = SepararCuits(textoNormalizado);
        var emisorCuit = cuitsEmisor.FirstOrDefault();
        var receptorCuit = PrimerCuitDistintoDe(cuitsReceptor, emisorCuit);

        string? receptorNroDoc;
        int? receptorTipoDoc;
        if (receptorCuit is not null)
        {
            receptorNroDoc = receptorCuit;
            receptorTipoDoc = TipoDocCuit;
        }
        else
        {
            var dni = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.Dni, textoNormalizado);
            receptorNroDoc = PatronesFactura.SoloDigitos(dni);
            var tieneDni = receptorNroDoc is not null;
            receptorTipoDoc = tieneDni ? TipoDocDni : null;
        }

        var esConsumidorFinal = PatronesFactura.ConsumidorFinal.IsMatch(textoNormalizado);
        if (receptorNroDoc is null && esConsumidorFinal)
        {
            receptorNroDoc = "0";
            receptorTipoDoc = TipoDocConsumidorFinal;
        }

        var razonSocial = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.RazonSocialReceptor, textoNormalizado);
        var receptorRazonSocial = razonSocial?.Trim();

        var lectura = new LecturaDocumentos(emisorCuit, receptorTipoDoc, receptorNroDoc, receptorRazonSocial);
        return lectura;
    }

    // Los CUIT antes de la marca de cliente son del emisor y los de después, del receptor.
    // Sin marca: el primero es del emisor y el resto del receptor.
    private (List<string> Emisor, List<string> Receptor) SepararCuits(string texto)
    {
        var marcaCliente = PatronesFactura.MarcaCliente.Match(texto);
        int? posicionMarca = marcaCliente.Success ? marcaCliente.Index : null;

        var cuitsEmisor = new List<string>();
        var cuitsReceptor = new List<string>();
        var coincidencias = PatronesFactura.Cuit.Matches(texto);
        foreach (Match coincidencia in coincidencias)
        {
            var cuit = PatronesFactura.SoloDigitos(coincidencia.Value)!;
            var esValido = _validarCuitService.EsValido(cuit);
            if (!esValido)
            {
                continue;
            }

            var estaAntesDeLaMarca = posicionMarca is null || coincidencia.Index < posicionMarca;
            if (estaAntesDeLaMarca)
            {
                cuitsEmisor.Add(cuit);
            }
            else
            {
                cuitsReceptor.Add(cuit);
            }
        }

        var hayVariosSinMarca = posicionMarca is null && cuitsEmisor.Count > 1;
        if (hayVariosSinMarca)
        {
            var primerCuit = cuitsEmisor[0];
            var restoDeCuits = cuitsEmisor.Skip(1).ToList();
            return (new List<string> { primerCuit }, restoDeCuits);
        }

        return (cuitsEmisor, cuitsReceptor);
    }

    private static string? PrimerCuitDistintoDe(List<string> cuits, string? cuitExcluido)
    {
        foreach (var cuit in cuits)
        {
            if (cuit != cuitExcluido)
            {
                return cuit;
            }
        }

        return null;
    }
}
