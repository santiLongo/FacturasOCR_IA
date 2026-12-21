# SPEC — Extracción solo con IA

Estado: **postergada** (2026-12-21: se deja el código como está por ahora). Anotada el 2026-12-08. Todas las decisiones de la sección 6 están tomadas, salvo la de tiempo de respuesta (5), que se mide al implementar.

## Objetivo

Que los datos de la factura los saque solamente la IA. Se eliminan las regex y el cruce texto vs IA.
El contrato de `POST /extraer` (sección 1 de `SPEC.md`) **no cambia**: mismo JSON `{ data, warnings, errors }`.

Motivo: la lectura por regex es difícil de entender y mantener, y falla con formatos de factura que no contempla (ejemplo: una Factura A con punto de venta 2619, donde no encontró ni el total ni el CAE).

---

## 1. Cómo le llega la factura a la IA

**Criterio de elección: lo más barato posible, en recursos y en plata.** Costo monetario cero: nada de APIs pagas; todo corre local (Ollama, pdftotext, tesseract, ImageMagick son gratis).

Modelo: **`qwen2.5:3b`**, el que ya usamos (~2 GB de RAM, ~20 s por factura en CPU). Es liviano, pero **solo entiende texto**: no puede leer una imagen ni un PDF.
Pasar por texto también es lo más barato: los modelos de visión piden bastante más memoria y tardan más.
Plan B si hace falta todavía menos recursos: `qwen2.5:1.5b`, aceptando que lee peor.
Por eso la factura se convierte a texto antes de mandarla, igual que hoy:

- **PDF con texto:** `pdftotext -layout` (sin cambios).
- **PDF escaneado o imagen:** render con `pdftoppm` + preprocesado con ImageMagick + OCR con `tesseract` (sin cambios).
- Ese texto va a la IA. **Nada de regex:** todos los campos salen de la respuesta de la IA.

Se mantiene `ObtenerTexto/` (strategies + resolver) y toda la Infrastructure actual.

Riesgos de esta elección (asumidos):
- El 3B lee peor que uno más grande: en la prueba con `factura_a_electronica.pdf` devolvió `numero = 1` en vez de 8027 y la fecha mal por un mes. Hoy eso lo tapan las regex; sin regex, **va directo a la respuesta**.
- La calidad del OCR sigue importando: si tesseract no lee el recuadro de totales (problema conocido con `factura_a_foto.jpg`), la IA tampoco va a tener el total.

Si con estos fixtures el 3B no alcanza, la siguiente opción gratuita es `qwen2.5:7b` (texto, ~5 GB de RAM y más lento). Un modelo de visión (`qwen2.5vl`) eliminaría tesseract, pero va en contra del criterio de costo: pide más memoria y tarda más.

---

## 2. Qué se va

- `LeerConRegex/` completo (los 5 servicios, `PatronesFactura` y los records de lectura).
- `CruzarLecturasService` y los warnings `Lecturas distintas: ...`.
- La opción `Ollama:Habilitado` (ver decisión 6).
- Tests de regex y de cruce.
- Los fixtures `*.layout.txt` / `*.ocr.txt` **se quedan**: siguen siendo el texto que recibe la IA en los tests del handler.

## 3. Qué queda

- `ObtenerTexto/` completo y la Infrastructure (pdftotext, pdftoppm, ImageMagick, tesseract, cliente de Ollama). El Dockerfile no cambia.
- La API: endpoints, API key, códigos HTTP, detección por magic bytes, límite de 10 MB.
- `ValidarFacturaService`: los mismos errors y warnings de la sección 7 de `SPEC.md`, menos el de `letra` (ya no hay "letra leída" aparte; o se compara la letra que devuelve la IA contra la del catálogo).
- `ValidarCuitService`, `ParsearFechaService`, `ParsearImporteService`: se siguen usando para normalizar lo que devuelve la IA.
- `TiposComprobante` (catálogo).

## 4. Qué cambia en la IA

- **Schema ampliado.** Antes algunos datos salían solo de las regex; ahora los tiene que devolver la IA:
  `iva` (lista de alícuota + importe), `no_gravado`, `exento`, `percepcion_iva`, `percepcion_iibb`, `otros_tributos`, `condicion_venta`, `receptor_tipo_doc`.
- **Prompt:** el mismo criterio que el actual (emisor vs receptor, solo dígitos, fechas ISO, total final y no subtotal, null si no se ve), más las reglas para los campos nuevos.
- **Mapeo:** el mismo de `LeerFacturaConIaService` (solo dígitos, tipo por catálogo si el código es inválido, tipo de doc por largo) más los campos nuevos.
- `ivaTotal`: suma de `iva[]`; si la IA no detalla alícuotas, usar su `iva_total`.

## 5. Si la IA falla

Hoy la IA es opcional: si falla, se agrega `warnings._ia` y se sigue con el texto. Ahora es la única fuente, así que **si la IA falla la request falla**:

- HTTP **422** con `{ "detalle": "No se pudo leer correctamente el archivo" }`. Es el mismo formato que ya usa el 422 actual.
- "Falla" incluye: timeout, Ollama caído, modelo no descargado (404), respuesta vacía o JSON inválido.
- El motivo técnico (por ejemplo `404 (Not Found)`) **no** va en la respuesta; se escribe en el log para poder debuggear.
- Se elimina `warnings._ia`.

---

## 6. Decisiones abiertas (resolver antes de empezar)

1. ~~¿Visión o texto?~~ **Decidido:** texto, con `qwen2.5:3b`.
2. ~~Modelo y memoria.~~ **Decidido:** `qwen2.5:3b` (entra cómodo en los 6 GB del compose).
3. ~~IA caída o respuesta inválida.~~ **Decidido:** 422 con `{ "detalle": "No se pudo leer correctamente el archivo" }` (ver sección 5).
4. ~~Reintento.~~ **Decidido:** si la IA devuelve un `emisorCuit` que no pasa el dígito verificador o un `autorizacionCodigo` que no tiene 14 dígitos, se le pide **una vez más**. Si la segunda respuesta sigue mal, se usa igual y el campo queda en `errors` con el mensaje de validación de siempre (`CUIT inválido (dígito verificador): ...` / `Debe tener 14 dígitos: ...`). El resto de los datos se devuelve normal (HTTP 200).
   - Si en el reintento la IA directamente falla (timeout, JSON inválido), se usa la primera respuesta.
5. **Tiempo de respuesta.** Con el 3B en CPU tarda unos 20 s por factura (medido con `factura_a_electronica.pdf`). ¿El backend consumidor tolera eso o hace falta una cola? (las colas hoy están fuera de alcance).
6. ~~`Ollama:Habilitado`.~~ **Decidido:** se elimina de `OllamaOptions`, `appsettings.json`, `docker-compose.yml` y de los tests (que ya mockean `IOllamaClient`). La IA siempre se llama.

---

## 7. Tests (TDD, como manda `CLAUDE.md`)

Unitarios, con `IOllamaClient` mockeado:

1. `LeerFacturaConIaService`: JSON válido con todos los campos nuevos → mapea bien (incluye `iva[]`).
2. El prompt lleva el texto obtenido (cortado a 7000 caracteres) y el schema ampliado.
3. IA falla (excepción, respuesta vacía, JSON inválido) → la API devuelve 422 con `"No se pudo leer correctamente el archivo"` y el motivo queda en el log.
4. `ExtraerFacturaHandler`: con la respuesta de la IA mockeada a partir de cada `*.esperado.json`, la respuesta serializada es igual al esperado.
5. Reintento: la primera respuesta trae un CUIT inválido y la segunda uno válido → se usa la segunda, sin errors. Las dos inválidas → `errors.emisorCuit`. Lo mismo con el CAE. El cliente se llama exactamente 2 veces, nunca 3.
6. `ValidarFacturaService`: los tests actuales siguen valiendo (salvo el de `letra`, según cómo quede).

Integración (contenedor con Ollama y el modelo descargado):

7. Cada fixture (`factura_a_electronica.pdf`, `factura_a_foto.jpg`, `factura_a_foto_cortada.jpg`) contra su `.esperado.json`, comparando **campos principales + errors**. La IA no es determinística entre versiones de modelo: si difieren campos secundarios, informarlo y no fallar.
8. Agregar como fixture la factura con punto de venta 2619 que hoy no lee el total ni el CAE.
