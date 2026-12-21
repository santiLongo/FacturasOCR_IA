namespace FacturaExtractor.Application.Modelos;

public record FacturaData
{
    public int? TipoComprobante { get; init; }
    public string? TipoComprobanteDesc { get; init; }
    public string? Letra { get; init; }
    public int? PuntoVenta { get; init; }
    public int? Numero { get; init; }
    public string? NumeroFormateado { get; init; }
    public DateOnly? FechaEmision { get; init; }
    public string? Moneda { get; init; }
    public string? CondicionVenta { get; init; }

    public string? EmisorCuit { get; init; }
    public string? EmisorRazonSocial { get; init; }
    public string? EmisorCondicionIva { get; init; }

    public int? ReceptorTipoDoc { get; init; }
    public string? ReceptorNroDoc { get; init; }
    public string? ReceptorRazonSocial { get; init; }
    public string? ReceptorCondicionIva { get; init; }

    public decimal? NetoGravado { get; init; }
    public decimal? NoGravado { get; init; }
    public decimal? Exento { get; init; }
    public List<AlicuotaIva> Iva { get; init; } = new();
    public decimal? IvaTotal { get; init; }
    public decimal? PercepcionIva { get; init; }
    public decimal? PercepcionIibb { get; init; }
    public decimal? OtrosTributos { get; init; }
    public decimal? Total { get; init; }

    public string? AutorizacionTipo { get; init; }
    public string? AutorizacionCodigo { get; init; }
    public DateOnly? AutorizacionVencimiento { get; init; }
}
