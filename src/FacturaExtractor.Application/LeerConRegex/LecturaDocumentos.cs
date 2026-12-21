namespace FacturaExtractor.Application.LeerConRegex;

public record LecturaDocumentos(
    string? EmisorCuit,
    int? ReceptorTipoDoc,
    string? ReceptorNroDoc,
    string? ReceptorRazonSocial);
