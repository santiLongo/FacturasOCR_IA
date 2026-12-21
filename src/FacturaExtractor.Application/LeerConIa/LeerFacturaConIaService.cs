using System.Text.Json;
using FacturaExtractor.Application.Abstracciones;
using FacturaExtractor.Application.LeerConRegex;
using FacturaExtractor.Application.Modelos;
using FacturaExtractor.Application.Modelos.Opciones;
using FacturaExtractor.Application.Servicios;
using Microsoft.Extensions.Options;

namespace FacturaExtractor.Application.LeerConIa;

public class LeerFacturaConIaService
{
    private const string PrefijoError = "IA no disponible, solo se usó lectura de texto: ";
    private const int TipoDocCuit = 80;
    private const int TipoDocDni = 96;

    private readonly IOllamaClient _ollamaClient;
    private readonly FacturaExtractorOptions _opciones;
    private readonly ParsearFechaService _parsearFechaService;
    private readonly ParsearImporteService _parsearImporteService;

    public LeerFacturaConIaService(
        IOllamaClient ollamaClient,
        IOptions<FacturaExtractorOptions> opciones,
        ParsearFechaService parsearFechaService,
        ParsearImporteService parsearImporteService)
    {
        _ollamaClient = ollamaClient;
        _opciones = opciones.Value;
        _parsearFechaService = parsearFechaService;
        _parsearImporteService = parsearImporteService;
    }

    public async Task<ResultadoLecturaIa> Leer(string texto)
    {
        var iaHabilitada = _opciones.Ollama.Habilitado;
        if (!iaHabilitada)
        {
            return new ResultadoLecturaIa(null, null);
        }

        var prompt = ArmarPrompt(texto);

        // La IA es un complemento: si falla por cualquier motivo se sigue solo con la lectura de texto.
        try
        {
            var respuesta = await _ollamaClient.Generar(prompt, PromptFactura.SchemaJson);
            if (string.IsNullOrWhiteSpace(respuesta))
            {
                return new ResultadoLecturaIa(null, PrefijoError + "respuesta vacía");
            }

            var lectura = MapearRespuesta(respuesta);
            return new ResultadoLecturaIa(lectura, null);
        }
        catch (Exception excepcion)
        {
            return new ResultadoLecturaIa(null, PrefijoError + excepcion.Message);
        }
    }

    private static string ArmarPrompt(string texto)
    {
        var largoMaximo = Math.Min(texto.Length, PromptFactura.MaximoCaracteresTexto);
        var textoCortado = texto.Substring(0, largoMaximo);
        var prompt = PromptFactura.Prompt.Replace(PromptFactura.MarcadorTexto, textoCortado);
        return prompt;
    }

    // Lleva la respuesta a los mismos tipos que la lectura por regex.
    private LecturaFactura MapearRespuesta(string respuestaJson)
    {
        using var documento = JsonDocument.Parse(respuestaJson);
        var raiz = documento.RootElement;
        var esObjeto = raiz.ValueKind == JsonValueKind.Object;
        if (!esObjeto)
        {
            throw new JsonException($"Se esperaba un objeto JSON y llegó {raiz.ValueKind}");
        }

        var tipoTextoLeido = LeerTexto(raiz, "tipo_comprobante");
        var tipoTexto = TiposComprobante.NormalizarTipoTexto(tipoTextoLeido);
        var letra = LeerLetra(raiz);
        var tipoComprobante = ResolverTipoComprobante(raiz, tipoTexto, letra);
        var receptorNroDoc = LeerDigitos(raiz, "receptor_documento");
        var receptorTipoDoc = DeducirTipoDoc(receptorNroDoc);

        var lectura = new LecturaFactura
        {
            TipoComprobante = tipoComprobante,
            TipoTexto = tipoTexto,
            Letra = letra,
            PuntoVenta = LeerEntero(raiz, "punto_venta"),
            Numero = LeerEntero(raiz, "numero"),
            FechaEmision = LeerFecha(raiz, "fecha_emision"),
            Moneda = LeerTexto(raiz, "moneda"),

            EmisorCuit = LeerDigitos(raiz, "emisor_cuit"),
            EmisorRazonSocial = LeerTexto(raiz, "emisor_razon_social"),
            EmisorCondicionIva = LeerTexto(raiz, "emisor_condicion_iva"),

            ReceptorTipoDoc = receptorTipoDoc,
            ReceptorNroDoc = receptorNroDoc,
            ReceptorRazonSocial = LeerTexto(raiz, "receptor_razon_social"),
            ReceptorCondicionIva = LeerTexto(raiz, "receptor_condicion_iva"),

            NetoGravado = LeerImporte(raiz, "neto_gravado"),
            IvaTotal = LeerImporte(raiz, "iva_total"),
            Total = LeerImporte(raiz, "total"),

            AutorizacionTipo = LeerTexto(raiz, "autorizacion_tipo"),
            AutorizacionCodigo = LeerDigitos(raiz, "autorizacion_codigo"),
            AutorizacionVencimiento = LeerFecha(raiz, "autorizacion_vencimiento")
        };
        return lectura;
    }

    private static string? LeerLetra(JsonElement raiz)
    {
        var letra = LeerTexto(raiz, "letra");
        if (string.IsNullOrEmpty(letra))
        {
            return null;
        }

        var letraMayuscula = letra.ToUpperInvariant();
        return letraMayuscula;
    }

    // Si el código que devolvió la IA no está en el catálogo, se deduce de tipo + letra.
    private static int? ResolverTipoComprobante(JsonElement raiz, string? tipoTexto, string? letra)
    {
        var codigoLeido = LeerEntero(raiz, "codigo_tipo");
        var codigoExiste = TiposComprobante.Existe(codigoLeido);
        if (codigoExiste)
        {
            return codigoLeido;
        }

        if (letra is null)
        {
            return null;
        }

        var tipoParaBuscar = tipoTexto ?? TiposComprobante.Factura;
        var codigo = TiposComprobante.BuscarCodigo(tipoParaBuscar, letra);
        return codigo;
    }

    private static int? DeducirTipoDoc(string? documento)
    {
        if (documento is null)
        {
            return null;
        }

        var esCuit = documento.Length == 11;
        if (esCuit)
        {
            return TipoDocCuit;
        }

        var esDni = documento.Length is 7 or 8;
        if (esDni)
        {
            return TipoDocDni;
        }

        return null;
    }

    private static int? LeerEntero(JsonElement raiz, string propiedad)
    {
        var texto = LeerTexto(raiz, propiedad);
        var entero = PatronesFactura.ConvertirAEntero(texto);
        return entero;
    }

    private static string? LeerDigitos(JsonElement raiz, string propiedad)
    {
        var texto = LeerTexto(raiz, propiedad);
        var digitos = PatronesFactura.SoloDigitos(texto);
        return digitos;
    }

    private DateOnly? LeerFecha(JsonElement raiz, string propiedad)
    {
        var texto = LeerTexto(raiz, propiedad);
        var fecha = _parsearFechaService.Parsear(texto);
        return fecha;
    }

    private decimal? LeerImporte(JsonElement raiz, string propiedad)
    {
        var texto = LeerTexto(raiz, propiedad);
        var importe = _parsearImporteService.Parsear(texto);
        return importe;
    }

    // El modelo a veces devuelve números como string y viceversa: se lee todo como texto y se parsea después.
    private static string? LeerTexto(JsonElement raiz, string propiedad)
    {
        var existe = raiz.TryGetProperty(propiedad, out var valor);
        if (!existe)
        {
            return null;
        }

        var tipoValor = valor.ValueKind;
        if (tipoValor == JsonValueKind.Null)
        {
            return null;
        }

        if (tipoValor == JsonValueKind.String)
        {
            var texto = valor.GetString();
            return texto;
        }

        var textoCrudo = valor.GetRawText();
        return textoCrudo;
    }
}
