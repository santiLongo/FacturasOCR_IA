# SPEC — Migrar factura-extractor a .NET 8

## Objetivo

Portar `referencia-python/` a una Web API en .NET 8. Tiene que devolver exactamente el mismo contrato JSON y pasar los mismos casos de prueba.

- Reglas de código: `CLAUDE.md` (va en la raíz del repo). Seguir el flujo TDD que define.
- **No hay lectura de QR.** Todos los datos salen del texto: regex + IA local, cruzados entre sí.
- La referencia de comportamiento es `referencia-python/extractor.py`. Las regex, el prompt y el schema de la IA se portan **tal cual** desde ahí. Si algo de esta spec contradice al Python, avisar antes de decidir.
- Los fixtures reales están en `fixtures/` (ver sección 9).

---

## 1. Contrato

`POST /extraer` — `multipart/form-data`, campo `file`. Acepta PDF, JPG, PNG y TIFF. Máximo 10 MB.

Header `x-api-key`. Si `FacturaExtractor:ApiKey` está vacío en la config, no se valida.

| Situación | HTTP |
|---|---|
| OK (aunque haya errors/warnings) | 200 |
| API key inválida | 401 |
| Formato no soportado (se detecta por magic bytes, no por extensión) | 400 |
| Archivo de más de 10 MB | 413 |
| Excepción al procesar (binario externo que falla, PDF corrupto) | 422, con `{ "detalle": "..." }` |

`GET /health` → `{ "ok": true }`

Respuesta 200 (camelCase, se serializan los null, fechas `yyyy-MM-dd`):

```json
{
  "data": {
    "tipoComprobante": 1,
    "tipoComprobanteDesc": "Factura A",
    "letra": "A",
    "puntoVenta": 216,
    "numero": 8027,
    "numeroFormateado": "00216-00008027",
    "fechaEmision": "2026-09-30",
    "moneda": "PES",
    "condicionVenta": "CTDO - 7 DÍAS FF",
    "emisorCuit": "30627062490",
    "emisorRazonSocial": null,
    "emisorCondicionIva": null,
    "receptorTipoDoc": 80,
    "receptorNroDoc": "30707514627",
    "receptorRazonSocial": "GRA FER S R L",
    "receptorCondicionIva": null,
    "netoGravado": 599569.43,
    "noGravado": null,
    "exento": null,
    "iva": [ { "alicuota": 21.0, "importe": 125909.58 } ],
    "ivaTotal": 125909.58,
    "percepcionIva": null,
    "percepcionIibb": null,
    "otrosTributos": null,
    "total": 725479.01,
    "autorizacionTipo": "CAE",
    "autorizacionCodigo": "86395381748514",
    "autorizacionVencimiento": "2026-10-10"
  },
  "warnings": { },
  "errors": { }
}
```

- `warnings` y `errors` son `Dictionary<string, string>`. La clave es el nombre de la propiedad de `data` (camelCase). Única excepción: `_ia`.
- `autorizacionTipo`: `CAE` | `CAEA` | `CAI`.
- `receptorTipoDoc`: 80 CUIT, 86 CUIL, 96 DNI, 99 Consumidor Final (con `receptorNroDoc = "0"`).
- `moneda`: `PES` o `DOL`.
- `numeroFormateado`: `{puntoVenta:D5}-{numero:D8}`. Si falta alguno de los dos, va `null`.

---

## 2. Estructura de la solución

```
FacturaExtractor.sln
CLAUDE.md
src/
  FacturaExtractor.Api/
    Program.cs                      endpoints, DI, JsonOptions
    ApiKeyEndpointFilter.cs
    appsettings.json
  FacturaExtractor.Application/
    ExtraerFactura/
      ExtraerFacturaCommand.cs      record(byte[] Archivo)
      ExtraerFacturaResponse.cs     record(FacturaData Data, Dictionary<string,string> Warnings, Dictionary<string,string> Errors)
      ExtraerFacturaHandler.cs
    Modelos/
      FacturaData.cs                record con todas las propiedades del contrato
      AlicuotaIva.cs
      LecturaFactura.cs             lo que lee UNA fuente (regex o IA): todas las propiedades nullable
      TipoArchivo.cs                enum Pdf, Imagen, NoSoportado
      TiposComprobante.cs           catálogo código -> (descripción, letra) y búsqueda inversa
      Opciones/FacturaExtractorOptions.cs
    ObtenerTexto/
      IObtenerTextoStrategy.cs
      ObtenerTextoPdfStrategy.cs    pdftotext; si queda vacío -> renderizar páginas + OCR
      ObtenerTextoImagenStrategy.cs preprocesar imagen + OCR
      ObtenerTextoResolver.cs       TipoArchivo -> strategy (único lugar donde se decide)
    LeerConRegex/
      LeerFacturaConRegexService.cs orquesta los 4 de abajo y arma LecturaFactura
      LeerAutorizacionService.cs
      LeerComprobanteService.cs     tipo, letra, pto vta, número, fecha, moneda, condición de venta
      LeerDocumentosService.cs      CUIT emisor, doc receptor, razón social receptor
      LeerImportesService.cs
      PatronesFactura.cs            las regex, con [GeneratedRegex]
    LeerConIa/
      LeerFacturaConIaService.cs    arma el prompt, llama a IOllamaClient, mapea a LecturaFactura
      PromptFactura.cs              prompt + JSON schema (copiados del Python)
    Servicios/
      DetectarTipoArchivoService.cs
      CruzarLecturasService.cs      regex vs IA -> FacturaData + warnings
      ValidarFacturaService.cs      FacturaData -> errors + warnings
      ValidarCuitService.cs
      ParsearImporteService.cs
      ParsearFechaService.cs
    Abstracciones/
      IPdfTextoExtractor.cs         byte[] -> string
      IPdfRenderizador.cs           byte[] -> List<byte[]> (PNG por página)
      IImagenPreprocesador.cs       byte[] -> byte[]
      IOcrMotor.cs                  byte[] imagen -> string
      IOllamaClient.cs              Task<string?> Generar(prompt, schemaJson)  (null si falla; ver sección 6)
  FacturaExtractor.Infrastructure/
    ProcesoExternoRunner.cs         Process.Start con stdin/stdout, timeout, exit code
    PdftotextExtractor.cs           pdftotext -layout -l 3 - -
    PdftoppmRenderizador.cs         pdftoppm -r 250 -png -l 3 (en carpeta temporal; borrarla al final)
    ImageMagickPreprocesador.cs     magick in -auto-orient -colorspace Gray -normalize -resize "1800x1800<" png:-
    TesseractOcrMotor.cs            tesseract stdin stdout -l spa --psm 6 -c preserve_interword_spaces=1
    OllamaClient.cs                 HttpClient tipado
tests/
  FacturaExtractor.Tests/           xUnit + NSubstitute + FluentAssertions
    Fixtures/                       copia de /fixtures (CopyToOutputDirectory)
```

Notas:
- No hay base de datos, así que no hay repositorios (la regla 3 no aplica).
- Las herramientas externas (pdftotext, pdftoppm, tesseract, magick) se llaman por CLI desde Infrastructure, siempre detrás de una interfaz. No usar NuGets con binarios nativos: en Linux arm64 dan problemas.
- Nada de `if`/`switch` por tipo de archivo fuera de `ObtenerTextoResolver`.

---

## 3. Handler

```
ExtraerFacturaHandler.Handle(command):
  tipoArchivo   = DetectarTipoArchivoService.Detectar(command.Archivo)
  strategy      = ObtenerTextoResolver.Resolver(tipoArchivo)
  texto         = await strategy.ObtenerTexto(command.Archivo)
  lecturaRegex  = LeerFacturaConRegexService.Leer(texto)
  resultadoIa   = await LeerFacturaConIaService.Leer(texto)     // LecturaFactura? + error opcional
  cruce         = CruzarLecturasService.Cruzar(lecturaRegex, resultadoIa.Lectura)   // FacturaData + warnings
  validacion    = ValidarFacturaService.Validar(cruce.Data, lecturaRegex, resultadoIa.Lectura)
  warnings      = cruce.Warnings + validacion.Warnings (+ "_ia" si la IA falló)
  quitar de warnings toda clave que ya esté en errors
  return new ExtraerFacturaResponse(cruce.Data, warnings, validacion.Errors)
```

- `DetectarTipoArchivoService` decide por magic bytes:
  - `%PDF` → Pdf
  - `FF D8 FF` (JPG), `89 50 4E 47 0D 0A 1A 0A` (PNG), `49 49 2A 00` / `4D 4D 00 2A` (TIFF) → Imagen
  - cualquier otro → NoSoportado. El endpoint devuelve 400 antes de llamar al handler.
- `ObtenerTextoPdfStrategy`: si el texto, sin espacios en blanco, tiene menos de 80 caracteres, el PDF es un escaneo. Entonces renderiza las páginas (máximo 3), pasa cada una por `IImagenPreprocesador` y `IOcrMotor`, y concatena con `\n`.

---

## 4. Lectura con regex

Portar `extraer_regex` del Python. Antes de procesar, normalizar `\r\n` a `\n`. Todas las regex van con `IgnoreCase`, salvo la de la letra suelta, que es `Multiline`.

Puntos que no son obvios (están en el Python, los repito porque se rompen fácil):

| Dato | Regla |
|---|---|
| Autorización | Una sola regex para CAEA, CAE y CAI, en ese orden de alternativas. El separador entre "N" y el código es tolerante (`N[^\n]{0,4}?`) porque el OCR lee "Nº" como "N0%". El tipo sale de quitarle los no alfanuméricos a la etiqueta. |
| Vto. autorización | Primera fecha dentro de los 160 caracteres que siguen al código. Si no hay, busca la etiqueta "Vto. CAE/CAI". |
| Letra | Después de "Factura" / "Nota de Crédito/Débito" / "Recibo". Si no aparece ahí, busca una línea con 10 o más espacios y solo la letra (el recuadro del medio). |
| Tipo de comprobante | Primero "Código N° X". Si no hay, se arma con tipo de texto + letra usando `TiposComprobante`. |
| Pto vta / número | Patrón `\d{4,5}-\d{8}`. Si no hay, las etiquetas "Punto de Venta" y "Comp. Nro". |
| Fecha de emisión | Primero con etiqueta "Fecha (de emisión)". Si no hay, la primera fecha válida del texto, con año entre 2000 y 2100. |
| CUITs | Se buscan todas las coincidencias de `CUIT_RE` que pasen el dígito verificador. Las que están antes de la marca de cliente (`MARCA_CLIENTE`) son del emisor; las de después, del receptor. Si no hay marca, la primera es del emisor y la segunda del receptor. El receptor nunca puede ser igual al emisor. |
| Doc receptor | Si no hay CUIT de receptor: busca DNI (tipo 96). Si dice "Consumidor Final": `"0"`, tipo 99. |
| Total | La **última** coincidencia de "Total" que no esté precedida por "Sub" ni seguida de "Neto", "IVA" o "Gravado". |
| IVA | Una entrada `{alicuota, importe}` por cada "IVA xx,xx% importe". Las alícuotas sin importe se ignoran. |
| Moneda | `DOL` si aparece U$S, USD o "Dólares". Si no, `PES`. |

`ParsearImporteService` debe aceptar `1.234.567,89`, `1,234,567.89`, `1234567.89`, `1234567,89` y prefijos `$`. Devuelve `decimal?` redondeado a 2 decimales.

`ParsearFechaService` debe aceptar `dd/MM/yyyy`, `dd-MM-yyyy`, `yyyy-MM-dd`, `yyyyMMdd`, `dd/MM/yy` y `dd-MM-yy`. Devuelve `DateOnly?`. Si el año queda fuera de 2000–2100, devuelve null.

`ValidarCuitService`: 11 dígitos, pesos `5,4,3,2,7,6,5,4,3,2`. `dv = 11 - suma % 11`; si da 11 pasa a 0, y si da 10 pasa a 9.

---

## 5. Lectura con IA (Ollama)

- `POST {Ollama:Url}/api/generate` con este body:
  ```json
  { "model": "...", "prompt": "...", "format": <schema>, "stream": false, "keep_alive": "5m",
    "options": { "temperature": 0, "num_ctx": 4096 } }
  ```
- El prompt y el schema se copian de `LLM_PROMPT` y `LLM_SCHEMA` del Python. El texto se corta a 7000 caracteres.
- La respuesta es `response`: un string JSON que hay que deserializar y mapear a `LecturaFactura`, como hace `normalizar_llm`:
  - CUIT y documento: solo dígitos.
  - Tipo: se resuelve con `TiposComprobante` a partir de tipo + letra, si `codigo_tipo` no es válido.
  - Tipo de doc del receptor: 11 dígitos → 80; 7 u 8 dígitos → 96.
- Si `Ollama:Habilitado = false`: no se llama a la IA y no se agrega warning.
- Si la llamada falla (timeout, conexión, JSON inválido): `Lectura = null` y se agrega `warnings["_ia"] = "IA no disponible, solo se usó lectura de texto: {mensaje}"`. No se lanza la excepción.

---

## 6. Cruce regex vs IA (`CruzarLecturasService`)

**Campos principales:** `tipoComprobante`, `puntoVenta`, `numero`, `fechaEmision`, `emisorCuit`, `receptorNroDoc`, `total`, `autorizacionTipo`, `autorizacionCodigo`.

| Regex | IA | Resultado | Warning |
|---|---|---|---|
| null | null | null | — |
| X | null | X | — |
| null | Y | Y | — |
| X | X (iguales) | X | — |
| X | Y (distintos), Y válido y X inválido | Y | `Lecturas distintas: texto={X}, IA={Y}. Se usó IA (el otro es inválido).` |
| X | Y (distintos), cualquier otro caso | X | `Lecturas distintas: texto={X}, IA={Y}. Se usó texto.` |

- "Iguales":
  - Importes: diferencia ≤ 0.05.
  - Strings: `Trim` + comparación sin distinguir mayúsculas.
  - Números y fechas: igualdad.
- "Válido":
  - `emisorCuit`: pasa el dígito verificador.
  - `autorizacionCodigo`: 14 dígitos.
  - `tipoComprobante`: está en el catálogo.
  - `total`: mayor a 0.
  - Resto: no null.

**Campos secundarios (regex ?? IA):** `receptorRazonSocial`, `netoGravado`, `autorizacionVencimiento`.

**Solo de regex:** `noGravado`, `exento`, `iva`, `percepcionIva`, `percepcionIibb`, `otrosTributos`, `condicionVenta`.

**Solo de IA:** `emisorRazonSocial`, `emisorCondicionIva`, `receptorCondicionIva`.

**Otros:**
- `ivaTotal`: suma de `iva[].importe` si hay alícuotas; si no, `iva_total` de la IA.
- `letra`: la del catálogo para `tipoComprobante`; si el tipo no se conoce, regex ?? IA.
- `receptorTipoDoc`: regex ?? IA.
- `moneda`: regex ?? IA ?? `PES`.

---

## 7. Validación (`ValidarFacturaService`)

**Errors** (el dato falta o es inválido):

| Clave | Condición | Mensaje |
|---|---|---|
| cada obligatorio | null o vacío | `No se pudo leer` |
| `emisorCuit` | no pasa el dígito verificador | `CUIT inválido (dígito verificador): {v}` |
| `receptorNroDoc` | tipo 80/86 y no pasa el dígito verificador | `CUIT inválido (dígito verificador): {v}` |
| `autorizacionCodigo` | no tiene 14 dígitos | `Debe tener 14 dígitos: {v}` |
| `total` | ≤ 0 | `Total inválido: {v}` |
| `tipoComprobante` | no está en el catálogo | `Código de comprobante desconocido: {v}` |

Obligatorios: `tipoComprobante, letra, puntoVenta, numero, fechaEmision, emisorCuit, receptorTipoDoc, receptorNroDoc, total, autorizacionTipo, autorizacionCodigo`.

**Warnings** (el dato está y es válido, pero algo no cierra):

| Clave | Condición |
|---|---|
| `total` | La suma de neto + no gravado + exento + ivaTotal + percepciones + otros tributos difiere del total en más de 0.05. Solo si la suma es mayor a 0, y no pisa un warning de `total` que ya exista. |
| `autorizacionVencimiento` | El vencimiento es anterior a `fechaEmision`. |
| `letra` | La letra leída (regex ?? IA) no coincide con la del catálogo para `tipoComprobante`. |
| `receptorNroDoc` | Es igual a `emisorCuit`. |
| `fechaEmision` | Es posterior a hoy. Inyectar `TimeProvider` para poder testearlo. |

Si una clave está en errors, se saca de warnings.

---

## 8. Configuración y Docker

```json
"FacturaExtractor": {
  "ApiKey": "",
  "MaxPaginas": 3,
  "TimeoutProcesoSegundos": 30,
  "Ollama": { "Habilitado": true, "Url": "http://ollama:11434", "Modelo": "qwen2.5:3b", "TimeoutSegundos": 180 }
}
```

- **Dockerfile:** multi-stage, con `mcr.microsoft.com/dotnet/sdk:8.0` para compilar y `mcr.microsoft.com/dotnet/aspnet:8.0` para correr (ambas son multi-arch y funcionan en arm64). En la imagen final:
  ```
  apt-get install -y --no-install-recommends poppler-utils tesseract-ocr tesseract-ocr-spa imagemagick
  ```
  Con el ImageMagick de Debian el comando es `convert`, no `magick`. Hacer configurable el nombre del ejecutable.
- **docker-compose:** igual que `referencia-python/docker-compose.yml`, cambiando el servicio Python por el de .NET.

---

## 9. Tests (TDD, en este orden)

Fixtures en `tests/FacturaExtractor.Tests/Fixtures/`:

| Archivo | Qué es |
|---|---|
| `factura_a_electronica.pdf` | Factura A real, PDF con texto |
| `factura_a_electronica.layout.txt` | Salida de `pdftotext -layout` de ese PDF |
| `factura_a_foto.jpg` / `.ocr.txt` | La misma factura como imagen, y su texto OCR (tiene "CAE N0%") |
| `factura_a_foto_cortada.jpg` / `.ocr.txt` | Imagen sin la parte de abajo: no tiene total ni CAE |
| `factura_b_manual_cai.txt` | Texto de una factura B manual con CAI |
| `*.esperado.json` | Salida esperada del pipeline completo con la IA deshabilitada |

Tests unitarios. Los servicios de regex se testean contra los `.txt`, sin binarios:

1. `ValidarCuitService`: `30627062490` es válido; `30627062491` es inválido; 10 dígitos es inválido.
2. `ParsearImporteService`: cada formato de la sección 4; `"abc"` devuelve null.
3. `ParsearFechaService`: cada formato; año 1996 devuelve null.
4. `LeerAutorizacionService`:
   - layout → CAE, `86395381748514`, vto 2026-10-10
   - OCR → lo mismo
   - CAI → CAI, `51234567890123`, vto 2026-12-31
   - foto cortada → todo null
5. `LeerComprobanteService`:
   - layout → tipo 1, letra A, pto vta 216, número 8027, fecha 2026-09-30, condición "CTDO - 7 DÍAS FF"
   - CAI → tipo 6, pto vta 3, número 12345, fecha 2026-03-15
6. `LeerDocumentosService`:
   - layout → emisor `30627062490`, receptor `30707514627`, tipo 80, razón social "GRA FER S R L"
   - texto con "Consumidor Final" → `"0"`, tipo 99
   - texto con "DNI: 12.345.678" → `"12345678"`, tipo 96
7. `LeerImportesService`:
   - layout → neto 599569.43, iva `[21 → 125909.58]`, total 725479.01 (no el Sub Total)
   - CAI → total 12100.00
8. `CruzarLecturasService`: un test por cada fila de la tabla de la sección 6.
9. `ValidarFacturaService`: un test por cada fila de errors y de warnings, más el test de que se quita de warnings lo que está en errors.
10. `LeerFacturaConIaService`:
    - `IOllamaClient` mockeado con un JSON válido → mapea bien
    - el mock lanza una excepción → lectura null + error
    - la IA está deshabilitada → no llama al cliente
11. `ExtraerFacturaHandler`: mocks de `IPdfTextoExtractor`, `IPdfRenderizador`, `IImagenPreprocesador` e `IOcrMotor` (que devuelven el `.txt` del fixture), con la IA deshabilitada. Para cada fixture que tenga `.esperado.json`, la respuesta serializada tiene que ser igual.
    - Comparar el JSON semánticamente, con números por valor: `21.0` de Python y `21.00` de un `decimal` de .NET son iguales.
12. `ExtraerFacturaHandler`: el mock de IA devuelve el CUIT del emisor `30627062491` → `warnings.emisorCuit` dice "Se usó texto" y `data.emisorCuit` es `30627062490`.

Tests de integración (`[Trait("Categoria","Integracion")]`; necesitan los binarios, corren dentro del contenedor):

13. Pipeline completo con `factura_a_electronica.pdf`, `factura_a_foto.jpg` y `factura_a_foto_cortada.jpg`, con la IA deshabilitada. Cada uno tiene que coincidir con su `.esperado.json`.
    - El OCR de tesseract puede variar entre versiones. Si `receptorRazonSocial` o `condicionVenta` de las fotos difieren, comparar solo los campos principales, `errors` y `warnings`, y avisar.

---

## 10. Fuera de alcance

- Lectura de QR.
- Persistencia y colas.
- Llamar a ARCA: lo hace el backend consumidor con `data`.
