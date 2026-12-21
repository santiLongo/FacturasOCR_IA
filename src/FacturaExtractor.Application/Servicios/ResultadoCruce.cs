using FacturaExtractor.Application.Modelos;

namespace FacturaExtractor.Application.Servicios;

public record ResultadoCruce(FacturaData Data, Dictionary<string, string> Warnings);
