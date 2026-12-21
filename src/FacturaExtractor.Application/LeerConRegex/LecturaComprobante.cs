namespace FacturaExtractor.Application.LeerConRegex;

public record LecturaComprobante(
    int? TipoComprobante,
    string? TipoTexto,
    string? Letra,
    int? PuntoVenta,
    int? Numero,
    DateOnly? FechaEmision,
    string? Moneda,
    string? CondicionVenta);
