using FacturaExtractor.Application.Modelos;

namespace FacturaExtractor.Application.LeerConRegex;

public class LeerFacturaConRegexService
{
    private readonly LeerAutorizacionService _leerAutorizacionService;
    private readonly LeerComprobanteService _leerComprobanteService;
    private readonly LeerDocumentosService _leerDocumentosService;
    private readonly LeerImportesService _leerImportesService;

    public LeerFacturaConRegexService(
        LeerAutorizacionService leerAutorizacionService,
        LeerComprobanteService leerComprobanteService,
        LeerDocumentosService leerDocumentosService,
        LeerImportesService leerImportesService)
    {
        _leerAutorizacionService = leerAutorizacionService;
        _leerComprobanteService = leerComprobanteService;
        _leerDocumentosService = leerDocumentosService;
        _leerImportesService = leerImportesService;
    }

    public LecturaFactura Leer(string texto)
    {
        var textoNormalizado = PatronesFactura.NormalizarSaltosDeLinea(texto);

        var autorizacion = _leerAutorizacionService.Leer(textoNormalizado);
        var comprobante = _leerComprobanteService.Leer(textoNormalizado);
        var documentos = _leerDocumentosService.Leer(textoNormalizado);
        var importes = _leerImportesService.Leer(textoNormalizado);

        var lectura = new LecturaFactura
        {
            TipoComprobante = comprobante.TipoComprobante,
            TipoTexto = comprobante.TipoTexto,
            Letra = comprobante.Letra,
            PuntoVenta = comprobante.PuntoVenta,
            Numero = comprobante.Numero,
            FechaEmision = comprobante.FechaEmision,
            Moneda = comprobante.Moneda,
            CondicionVenta = comprobante.CondicionVenta,

            EmisorCuit = documentos.EmisorCuit,
            ReceptorTipoDoc = documentos.ReceptorTipoDoc,
            ReceptorNroDoc = documentos.ReceptorNroDoc,
            ReceptorRazonSocial = documentos.ReceptorRazonSocial,

            NetoGravado = importes.NetoGravado,
            NoGravado = importes.NoGravado,
            Exento = importes.Exento,
            Iva = importes.Iva,
            PercepcionIva = importes.PercepcionIva,
            PercepcionIibb = importes.PercepcionIibb,
            OtrosTributos = importes.OtrosTributos,
            Total = importes.Total,

            AutorizacionTipo = autorizacion.Tipo,
            AutorizacionCodigo = autorizacion.Codigo,
            AutorizacionVencimiento = autorizacion.Vencimiento
        };
        return lectura;
    }
}
