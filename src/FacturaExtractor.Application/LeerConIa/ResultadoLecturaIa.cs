using FacturaExtractor.Application.Modelos;

namespace FacturaExtractor.Application.LeerConIa;

public record ResultadoLecturaIa(LecturaFactura? Lectura, string? Error);
