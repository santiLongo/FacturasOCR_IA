using FacturaExtractor.Application.Modelos;

namespace FacturaExtractor.Application.ExtraerFactura;

public record ExtraerFacturaResponse(
    FacturaData Data,
    Dictionary<string, string> Warnings,
    Dictionary<string, string> Errors);
