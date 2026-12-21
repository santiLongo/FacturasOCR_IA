# factura-extractor (.NET 8)

Web API que lee comprobantes fiscales argentinos (PDF con texto, PDF escaneado, JPG, PNG, TIFF) y devuelve `{ data, warnings, errors }`.
Los datos salen del texto con dos lecturas que se cruzan entre sí: regex y una IA local (Ollama).

- `docs/SPEC.md`: contrato, reglas de lectura, cruce y validación.
- `CLAUDE.md`: reglas de escritura de código y flujo TDD.
- `fixtures/`: factura real, textos extraídos y salidas esperadas (los usan los tests).

## Endpoints

- `POST /extraer`: `multipart/form-data`, campo `file`, máximo 10 MB. Header `x-api-key` si `FacturaExtractor:ApiKey` está configurada.
- `GET /health` → `{ "ok": true }`

## Correr

```bash
docker compose up --build        # API en http://127.0.0.1:8010 + Ollama
```

## Tests

```bash
dotnet test FacturasOCR_IA.slnx                                   # unitarios (los de integración se saltean)
docker build --target pruebas -t factura-extractor-pruebas .     # imagen con pdftotext, tesseract e ImageMagick
docker run --rm factura-extractor-pruebas                        # todos, incluidos los de integración
```
