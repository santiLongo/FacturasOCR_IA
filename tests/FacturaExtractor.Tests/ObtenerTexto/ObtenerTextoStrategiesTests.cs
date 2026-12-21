using FacturaExtractor.Application.Abstracciones;
using FacturaExtractor.Application.ObtenerTexto;
using FacturaExtractor.Application.Servicios;

namespace FacturaExtractor.Tests.ObtenerTexto;

public class ObtenerTextoStrategiesTests
{
    private static readonly byte[] Pdf = { 1 };
    private static readonly byte[] Pagina1 = { 11 };
    private static readonly byte[] Pagina2 = { 12 };

    private readonly IPdfTextoExtractor _pdfTextoExtractor = Substitute.For<IPdfTextoExtractor>();
    private readonly IPdfRenderizador _pdfRenderizador = Substitute.For<IPdfRenderizador>();
    private readonly IImagenPreprocesador _imagenPreprocesador = Substitute.For<IImagenPreprocesador>();
    private readonly IOcrMotor _ocrMotor = Substitute.For<IOcrMotor>();

    private LeerImagenConOcrService CrearLeerImagenConOcr()
    {
        var service = new LeerImagenConOcrService(_imagenPreprocesador, _ocrMotor);
        return service;
    }

    [Fact]
    public async Task Pdf_con_texto_devuelve_el_texto_sin_OCR()
    {
        var textoPdf = new string('a', 80);
        _pdfTextoExtractor.ExtraerTexto(Pdf).Returns(textoPdf);
        var strategy = new ObtenerTextoPdfStrategy(_pdfTextoExtractor, _pdfRenderizador, CrearLeerImagenConOcr());

        var texto = await strategy.ObtenerTexto(Pdf);

        texto.Should().Be(textoPdf);
        await _pdfRenderizador.DidNotReceiveWithAnyArgs().RenderizarPaginas(default!);
    }

    [Fact]
    public async Task Pdf_escaneado_renderiza_preprocesa_y_hace_OCR_de_cada_pagina()
    {
        var textoCasiVacio = "  " + new string('a', 79) + "\n\n  ";
        _pdfTextoExtractor.ExtraerTexto(Pdf).Returns(textoCasiVacio);
        _pdfRenderizador.RenderizarPaginas(Pdf).Returns(new List<byte[]> { Pagina1, Pagina2 });
        var preprocesada1 = new byte[] { 21 };
        var preprocesada2 = new byte[] { 22 };
        _imagenPreprocesador.Preprocesar(Pagina1).Returns(preprocesada1);
        _imagenPreprocesador.Preprocesar(Pagina2).Returns(preprocesada2);
        _ocrMotor.LeerTexto(preprocesada1).Returns("pagina uno");
        _ocrMotor.LeerTexto(preprocesada2).Returns("pagina dos");
        var strategy = new ObtenerTextoPdfStrategy(_pdfTextoExtractor, _pdfRenderizador, CrearLeerImagenConOcr());

        var texto = await strategy.ObtenerTexto(Pdf);

        texto.Should().Be("pagina uno\npagina dos");
    }

    [Fact]
    public async Task Imagen_se_preprocesa_y_se_lee_con_OCR()
    {
        var imagen = new byte[] { 31 };
        var preprocesada = new byte[] { 32 };
        _imagenPreprocesador.Preprocesar(imagen).Returns(preprocesada);
        _ocrMotor.LeerTexto(preprocesada).Returns("texto de la foto");
        var strategy = new ObtenerTextoImagenStrategy(CrearLeerImagenConOcr());

        var texto = await strategy.ObtenerTexto(imagen);

        texto.Should().Be("texto de la foto");
    }
}
