namespace FacturaExtractor.Application.LeerConIa;

public static class PromptFactura
{
    public const string MarcadorTexto = "{texto}";
    public const int MaximoCaracteresTexto = 7000;

    public const string Prompt = """
        Sos un extractor de comprobantes fiscales argentinos. Devolvé SOLO JSON con el schema.
        Reglas:
        - EMISOR: quien emite (encabezado, con su CUIT, IIBB, inicio de actividades). RECEPTOR: el cliente/señor(es).
        - CUIT y documentos: solo dígitos (CUIT = 11 dígitos).
        - "0001-00001234" => punto_venta 1, numero 1234.
        - autorizacion: "CAE" (electrónica), "CAEA", o "CAI" (factura manual/talonario). Código = 14 dígitos.
        - Fechas YYYY-MM-DD. Importes como número con punto decimal (1.234,56 => 1234.56).
        - total = importe TOTAL final del comprobante (no subtotal).
        - Si un dato no aparece o no se lee, null. NO inventes.

        TEXTO (puede venir de OCR, con errores):
        {texto}
        """;

    public const string SchemaJson = """
        {
          "type": "object",
          "properties": {
            "tipo_comprobante": {"type": ["string", "null"], "enum": ["Factura", "Nota de Crédito", "Nota de Débito", "Recibo", "Factura de Crédito MiPyME", null]},
            "letra": {"type": ["string", "null"], "enum": ["A", "B", "C", "E", "M", null]},
            "codigo_tipo": {"type": ["integer", "null"]},
            "punto_venta": {"type": ["integer", "null"]},
            "numero": {"type": ["integer", "null"]},
            "fecha_emision": {"type": ["string", "null"]},
            "emisor_cuit": {"type": ["string", "null"]},
            "emisor_razon_social": {"type": ["string", "null"]},
            "emisor_condicion_iva": {"type": ["string", "null"]},
            "receptor_documento": {"type": ["string", "null"]},
            "receptor_razon_social": {"type": ["string", "null"]},
            "receptor_condicion_iva": {"type": ["string", "null"]},
            "autorizacion_tipo": {"type": ["string", "null"], "enum": ["CAE", "CAEA", "CAI", null]},
            "autorizacion_codigo": {"type": ["string", "null"]},
            "autorizacion_vencimiento": {"type": ["string", "null"]},
            "neto_gravado": {"type": ["number", "null"]},
            "iva_total": {"type": ["number", "null"]},
            "total": {"type": ["number", "null"]},
            "moneda": {"type": ["string", "null"], "enum": ["PES", "DOL", null]}
          },
          "required": ["tipo_comprobante", "letra", "punto_venta", "numero", "fecha_emision",
                       "emisor_cuit", "receptor_documento", "autorizacion_tipo", "autorizacion_codigo", "total"]
        }
        """;
}
