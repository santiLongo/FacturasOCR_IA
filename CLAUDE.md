# Reglas de escritura de código

El código tiene que poder leerlo y debuggearlo una persona sin ayuda de una IA.
Ante la duda, priorizar legibilidad y facilidad de debug por sobre la brevedad.

---

## 1. Nada de código inline

Cada paso intermedio va en su propia variable con un nombre que diga qué contiene.
Así se puede poner un breakpoint e inspeccionar cada resultado.

- No pasar el resultado de un método directamente como argumento de otro.
- Las condiciones de un `if` evalúan una variable o una comparación simple, nunca una llamada encadenada.
- No usar ternarios anidados.
- LINQ: se permiten method groups (`Where(EsValido)`, `Select(Mapear)`), pero el resultado se materializa en una variable **antes** del `foreach`, `if` o `return`.

```csharp
// ❌ Mal
if (!EsValido(ArmarEquivalencias(objeto)))
{
    return;
}

foreach (var item in lista.Where(EsValido).Select(Mapear).ToList())
{
}

// ✅ Bien
var equivalencias = ArmarEquivalencias(objeto);
var esValido = EsValido(equivalencias);
if (!esValido)
{
    return;
}

var itemsValidos = lista.Where(EsValido).ToList();
var itemsMapeados = itemsValidos.Select(Mapear).ToList();
foreach (var item in itemsMapeados)
{
}
```

---

## 2. Handlers, Commands y Responses

Cada caso de uso se resuelve con un **Handler** que recibe un **Command** y devuelve un **Response**.

- **Handler**: tiene un propósito de negocio completo (`ArmarFacturaServiciosHandler`). Orquesta, no implementa detalles.
- **Servicios**: propósito chico y único (`CalcularImpuestosService`, `AsignarNumeracionService`). Son los que se reutilizan entre handlers.
- Si dos handlers comparten lógica, esa lógica se extrae a un servicio; nunca un handler llama a otro handler.
- El handler no accede al `DbContext`: usa repositorios y servicios.
- Command y Response son `record`s inmutables.

Convención de nombres:
- `{Accion}Command`, `{Accion}Response`, `{Accion}Handler`
- Un archivo por clase, agrupados en una carpeta por caso de uso.

```csharp
public record ArmarFacturaServiciosCommand(int ClienteId, List<int> ServicioIds);

public record ArmarFacturaServiciosResponse(int FacturaId, decimal Total);

public class ArmarFacturaServiciosHandler
{
    private readonly IClienteRepository _clienteRepository;
    private readonly CalcularImpuestosService _calcularImpuestosService;
    private readonly AsignarNumeracionService _asignarNumeracionService;

    public ArmarFacturaServiciosHandler(
        IClienteRepository clienteRepository,
        CalcularImpuestosService calcularImpuestosService,
        AsignarNumeracionService asignarNumeracionService)
    {
        _clienteRepository = clienteRepository;
        _calcularImpuestosService = calcularImpuestosService;
        _asignarNumeracionService = asignarNumeracionService;
    }

    public async Task<ArmarFacturaServiciosResponse> Handle(ArmarFacturaServiciosCommand command)
    {
        var cliente = await _clienteRepository.GetById(command.ClienteId);
        var impuestos = _calcularImpuestosService.Calcular(cliente, ...);
        // ...
    }
}
```

---

## 3. Entidades solo a través de repositorios

- Toda entidad se lee y escribe **únicamente** a través de su repositorio. Nadie fuera de un repositorio usa el `DbContext`.
- Cada repositorio tiene su interfaz (`IFacturaRepository`).
- Los filtros se pasan con objetos de parámetros, no con muchos argumentos sueltos:
  - `{Entidad}QueryParams` para obtener uno.
  - `{Entidad}GetAllQueryParams` para listados.
- Los repositorios no contienen lógica de negocio: solo acceso a datos.

```csharp
public record FacturaGetAllQueryParams(
    int? ClienteId = null,
    DateTime? FechaDesde = null,
    DateTime? FechaHasta = null,
    bool IncluirAnuladas = false);

public interface IFacturaRepository
{
    Task<Factura?> GetById(int id);
    Task<List<Factura>> GetAll(FacturaGetAllQueryParams queryParams);
    Task Add(Factura factura);
}
```

---

## 4. Interfaces y Resolvers para variantes

Cuando una misma acción se resuelve distinto según la empresa o la situación:

- Se define una interfaz con la acción.
- Cada variante es una implementación separada.
- Un **Resolver** decide qué implementación usar.
- Prohibido resolver variantes con `if`/`switch` por empresa desparramados en el código. El único lugar donde se decide es el resolver.
- Agregar una variante nueva no debería requerir modificar handlers existentes.

```csharp
public interface ICalculoComisionStrategy
{
    decimal Calcular(Operacion operacion);
}

public class CalculoComisionEmpresaA : ICalculoComisionStrategy { /* ... */ }
public class CalculoComisionEmpresaB : ICalculoComisionStrategy { /* ... */ }

public class CalculoComisionResolver
{
    private readonly IServiceProvider _serviceProvider;

    public CalculoComisionResolver(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public ICalculoComisionStrategy Resolver(Empresa empresa)
    {
        return empresa switch
        {
            Empresa.A => _serviceProvider.GetRequiredService<CalculoComisionEmpresaA>(),
            Empresa.B => _serviceProvider.GetRequiredService<CalculoComisionEmpresaB>(),
            _ => throw new NotSupportedException($"Empresa no soportada: {empresa}")
        };
    }
}
```

---

## 5. Entidades (EF Core)

- La configuración de columnas va con **DataAnnotations** en las propiedades: `[Table]`, `[Key]`, `[Required]`, `[MaxLength]`, `[Column]`, `[Precision]`, etc.
- Las **relaciones** (`HasOne`/`WithMany`, claves foráneas, `DeleteBehavior`) van en `OnModelCreating`.
- No mezclar: no configurar columnas en Fluent API ni relaciones con annotations.

```csharp
[Table("Facturas")]
public class Factura
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(20)]
    public string Numero { get; set; } = string.Empty;

    [Precision(18, 2)]
    public decimal Total { get; set; }

    public int ClienteId { get; set; }
    public Cliente Cliente { get; set; } = null!;
}

// OnModelCreating
modelBuilder.Entity<Factura>()
    .HasOne(f => f.Cliente)
    .WithMany(c => c.Facturas)
    .HasForeignKey(f => f.ClienteId)
    .OnDelete(DeleteBehavior.Restrict);
```

---

## 6. Comentarios

- El código tiene que entenderse sin leer comentarios: los nombres de variables, métodos y clases son los que explican.
- No comentar **qué** hace el código. Solo se comenta el **por qué** cuando hay una decisión no obvia (un cálculo raro, una negación inesperada, un workaround de una API externa, una regla de negocio contraintuitiva).
- No dejar código comentado.
- No agregar XML docs (`///`) por defecto.

```csharp
// ❌ Mal
// Obtengo el cliente
var cliente = await _clienteRepository.GetById(id);

// ✅ Bien (explica algo que el código no puede decir solo)
// ARCA devuelve el importe con signo invertido para notas de crédito
var importe = -respuestaArca.Importe;
```

---

## Flujo TDD

1. Escribir el test primero, a partir del comportamiento esperado.
2. Ejecutarlo y confirmar que **falla** por el motivo correcto.
3. Escribir el código mínimo para que pase.
4. Refactorizar aplicando las reglas de este archivo, con los tests en verde.

- Un comportamiento por test.
- Nunca modificar un test existente para que pase; si el test parece estar mal, avisar antes de tocarlo.
- Los handlers se testean mockeando repositorios y servicios.
