using System.Text.RegularExpressions;
using FacturaExtractor.Application.Modelos;
using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Application.LeerConRegex;

public class LeerComprobanteService
{
    private readonly ParsearFechaService _parsearFechaService;

    public LeerComprobanteService(ParsearFechaService parsearFechaService)
    {
        _parsearFechaService = parsearFechaService;
    }

    public LecturaComprobante Leer(string texto)
    {
        var textoNormalizado = PatronesFactura.NormalizarSaltosDeLinea(texto);

        var tipoTextoLeido = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.TipoTexto, textoNormalizado);
        var tipoTexto = TiposComprobante.NormalizarTipoTexto(tipoTextoLeido);
        var letra = LeerLetra(textoNormalizado);
        var tipoComprobante = LeerTipoComprobante(textoNormalizado, tipoTexto, letra);
        var (puntoVenta, numero) = LeerPuntoVentaYNumero(textoNormalizado);
        var fechaEmision = LeerFechaEmision(textoNormalizado);
        var moneda = LeerMoneda(textoNormalizado);
        var condicionVenta = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.CondicionVenta, textoNormalizado);

        var lectura = new LecturaComprobante(
            tipoComprobante,
            tipoTexto,
            letra,
            puntoVenta,
            numero,
            fechaEmision,
            moneda,
            condicionVenta);
        return lectura;
    }

    private static string? LeerLetra(string texto)
    {
        var letra = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.LetraJuntoAlTipo, texto);
        if (letra is null)
        {
            letra = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.LetraSuelta, texto);
        }

        if (letra is null)
        {
            return null;
        }

        var letraMayuscula = letra.ToUpperInvariant();
        return letraMayuscula;
    }

    private static int? LeerTipoComprobante(string texto, string? tipoTexto, string? letra)
    {
        var codigoLeido = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.CodigoTipo, texto);
        var codigo = PatronesFactura.ConvertirAEntero(codigoLeido);
        var codigoExiste = TiposComprobante.Existe(codigo);
        if (codigoExiste)
        {
            return codigo;
        }

        if (letra is null)
        {
            return null;
        }

        var tipoParaBuscar = tipoTexto ?? TiposComprobante.Factura;
        var codigoPorTipoYLetra = TiposComprobante.BuscarCodigo(tipoParaBuscar, letra);
        return codigoPorTipoYLetra;
    }

    private static (int? PuntoVenta, int? Numero) LeerPuntoVentaYNumero(string texto)
    {
        var coincidencia = PatronesFactura.PuntoVentaYNumero.Match(texto);
        if (coincidencia.Success)
        {
            var puntoVentaConGuion = int.Parse(coincidencia.Groups[1].Value);
            var numeroConGuion = int.Parse(coincidencia.Groups[2].Value);
            return (puntoVentaConGuion, numeroConGuion);
        }

        var puntoVentaLeido = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.PuntoVentaConEtiqueta, texto);
        var numeroLeido = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.NumeroConEtiqueta, texto);
        var puntoVenta = PatronesFactura.ConvertirAEntero(puntoVentaLeido);
        var numero = PatronesFactura.ConvertirAEntero(numeroLeido);
        return (puntoVenta, numero);
    }

    private DateOnly? LeerFechaEmision(string texto)
    {
        var fechaConEtiqueta = PatronesFactura.BuscarPrimerGrupo(PatronesFactura.FechaEmisionConEtiqueta, texto);
        var fechaEmision = _parsearFechaService.Parsear(fechaConEtiqueta);
        if (fechaEmision is not null)
        {
            return fechaEmision;
        }

        var todasLasFechas = PatronesFactura.CualquierFecha.Matches(texto);
        foreach (Match fechaEncontrada in todasLasFechas)
        {
            var fechaValida = _parsearFechaService.Parsear(fechaEncontrada.Value);
            if (fechaValida is not null)
            {
                return fechaValida;
            }
        }

        return null;
    }

    // Sin dólares devuelve null (no "PES"): el default lo pone el cruce, para que la IA pueda aportar la moneda.
    private static string? LeerMoneda(string texto)
    {
        var tieneDolares = PatronesFactura.Dolares.IsMatch(texto);
        if (tieneDolares)
        {
            return "DOL";
        }

        return null;
    }
}
