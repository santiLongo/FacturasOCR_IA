namespace FacturaExtractor.Application.Servicios;

public record ResultadoValidacion(Dictionary<string, string> Errors, Dictionary<string, string> Warnings);
