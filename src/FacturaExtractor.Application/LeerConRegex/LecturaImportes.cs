using FacturaExtractor.Application.Modelos;

namespace FacturaExtractor.Application.LeerConRegex;

public record LecturaImportes(
    decimal? NetoGravado,
    decimal? NoGravado,
    decimal? Exento,
    List<AlicuotaIva> Iva,
    decimal? PercepcionIva,
    decimal? PercepcionIibb,
    decimal? OtrosTributos,
    decimal? Total);
