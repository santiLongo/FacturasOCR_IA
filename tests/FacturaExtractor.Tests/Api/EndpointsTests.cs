using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FacturaExtractor.Tests.Soporte;

namespace FacturaExtractor.Tests.Api;

public class EndpointsTests : IDisposable
{
    private readonly FabricaApi _fabrica;

    public EndpointsTests()
    {
        var configuracion = new Dictionary<string, string?>
        {
            ["FacturaExtractor:ApiKey"] = "secreta",
            ["FacturaExtractor:Ollama:Habilitado"] = "false"
        };
        _fabrica = new FabricaApi(configuracion);
        var layout = Fixtures.LeerTexto("factura_a_electronica.layout.txt");
        _fabrica.PdfTextoExtractor.ExtraerTexto(Arg.Any<byte[]>()).Returns(layout);
    }

    public void Dispose()
    {
        _fabrica.Dispose();
    }

    private HttpClient CrearCliente(string? apiKey = "secreta")
    {
        var cliente = _fabrica.CreateClient();
        if (apiKey is not null)
        {
            cliente.DefaultRequestHeaders.Add("x-api-key", apiKey);
        }

        return cliente;
    }

    private static MultipartFormDataContent ArmarFormulario(byte[] archivo, string nombre = "factura.pdf")
    {
        var contenidoArchivo = new ByteArrayContent(archivo);
        contenidoArchivo.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        var formulario = new MultipartFormDataContent { { contenidoArchivo, "file", nombre } };
        return formulario;
    }

    [Fact]
    public async Task Health_responde_ok()
    {
        var cliente = CrearCliente(apiKey: null);

        var respuesta = await cliente.GetFromJsonAsync<JsonObject>("/health");

        respuesta!["ok"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public async Task Extraer_devuelve_200_con_el_contrato_en_camelCase()
    {
        var cliente = CrearCliente();
        var pdf = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await cliente.PostAsync("/extraer", ArmarFormulario(pdf));

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = JsonNode.Parse(await respuesta.Content.ReadAsStringAsync());
        var esperado = JsonNode.Parse(Fixtures.LeerTexto("factura_a_electronica.esperado.json"));
        ComparadorJson.Diferencias(esperado, json).Should().BeEmpty();
    }

    [Fact]
    public async Task Fechas_salen_como_yyyy_MM_dd_y_los_null_se_serializan()
    {
        var cliente = CrearCliente();
        var pdf = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await cliente.PostAsync("/extraer", ArmarFormulario(pdf));

        var texto = await respuesta.Content.ReadAsStringAsync();
        texto.Should().Contain("\"fechaEmision\":\"2026-09-30\"");
        texto.Should().Contain("\"emisorRazonSocial\":null");
    }

    [Fact]
    public async Task Sin_api_key_devuelve_401()
    {
        var cliente = CrearCliente(apiKey: null);
        var pdf = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await cliente.PostAsync("/extraer", ArmarFormulario(pdf));

        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Con_api_key_incorrecta_devuelve_401()
    {
        var cliente = CrearCliente(apiKey: "otra");
        var pdf = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await cliente.PostAsync("/extraer", ArmarFormulario(pdf));

        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Con_api_key_vacia_en_la_config_no_se_valida()
    {
        using var fabricaSinApiKey = new FabricaApi(new Dictionary<string, string?>
        {
            ["FacturaExtractor:ApiKey"] = "",
            ["FacturaExtractor:Ollama:Habilitado"] = "false"
        });
        fabricaSinApiKey.PdfTextoExtractor.ExtraerTexto(Arg.Any<byte[]>()).Returns(Fixtures.LeerTexto("factura_a_electronica.layout.txt"));
        var cliente = fabricaSinApiKey.CreateClient();
        var pdf = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await cliente.PostAsync("/extraer", ArmarFormulario(pdf));

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Formato_no_soportado_por_magic_bytes_devuelve_400_aunque_la_extension_sea_pdf()
    {
        var cliente = CrearCliente();
        var zip = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x00 };

        var respuesta = await cliente.PostAsync("/extraer", ArmarFormulario(zip, "factura.pdf"));

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Sin_archivo_devuelve_400()
    {
        var cliente = CrearCliente();
        var formularioVacio = new MultipartFormDataContent { { new StringContent("x"), "otro" } };

        var respuesta = await cliente.PostAsync("/extraer", formularioVacio);

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Archivo_de_mas_de_10_MB_devuelve_413()
    {
        var cliente = CrearCliente();
        var pdfGrande = new byte[10 * 1024 * 1024 + 1];
        pdfGrande[0] = 0x25;
        pdfGrande[1] = 0x50;
        pdfGrande[2] = 0x44;
        pdfGrande[3] = 0x46;

        var respuesta = await cliente.PostAsync("/extraer", ArmarFormulario(pdfGrande));

        respuesta.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task Si_falla_el_procesamiento_devuelve_422_con_detalle()
    {
        _fabrica.PdfTextoExtractor.ExtraerTexto(Arg.Any<byte[]>()).Returns<string>(_ => throw new InvalidOperationException("PDF corrupto"));
        var cliente = CrearCliente();
        var pdf = Fixtures.LeerBytes("factura_a_electronica.pdf");

        var respuesta = await cliente.PostAsync("/extraer", ArmarFormulario(pdf));

        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var json = JsonNode.Parse(await respuesta.Content.ReadAsStringAsync())!;
        json["detalle"]!.GetValue<string>().Should().Contain("PDF corrupto");
    }
}
