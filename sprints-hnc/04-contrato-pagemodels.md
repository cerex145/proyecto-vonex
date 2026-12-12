# Sprint 4 | Contrato de los PageModels del directorio

**Estado.** Contrato acordado para implementación. La persona responsable aprobó aceptar únicamente móviles peruanos: nueve dígitos nacionales que comienzan en 9, con código de país `+51`; el formato normalizado será E.164 (`+519XXXXXXXX`).

## Páginas y handlers

Las cinco Razor Pages se ubican en `Pages/Contacts` y usan la autorización del Sprint 3. Los enlaces y formularios de cada ficha usan el `Id` interno en la ruta. El DNI se conserva como texto, incluidos los ceros iniciales.

| Ruta y PageModel | Handlers | Datos para la vista |
| --- | --- | --- |
| `/Contacts` · `IndexModel` | `OnGetAsync()` | Filtros `Q` y `Category` enlazados a `?q=…&category=…`, resultados `Contacts`, indicador `HasFilters` y mensaje `StatusMessage`. |
| `/Contacts/Create` · `CreateModel` | `OnGet()`, `OnPostAsync()` | `Input`. El GET prepara una fila vacía de teléfono y otra de correo. La vista permite agregar y quitar filas de ambos tipos. |
| `/Contacts/Details/{id:int}` · `DetailsModel` | `OnGetAsync(int id)` | `Contact` con todos sus medios. Su `Id` permite enlazar a editar y confirmar la baja. |
| `/Contacts/Edit/{id:int}` · `EditModel` | `OnGetAsync(int id)`, `OnPostAsync(int id)` | `ContactId` e `Input`. El GET precarga la ficha y sus medios. La vista permite agregar y quitar filas de ambos tipos. |
| `/Contacts/Delete/{id:int}` · `DeleteModel` | `OnGetAsync(int id)`, `OnPostAsync(int id)` | `Contact` para identificar la ficha antes de confirmar. Cancelar vuelve al detalle. La baja se ejecuta mediante el POST de confirmación con token antifalsificación. |

## Datos compartidos

- `ContactView` expone `Id`, `FirstNames`, `LastNames`, `Dni`, `Category`, `Phones` y `Emails`. Los medios son listas de valores de presentación. El listado y la presentación móvil muestran todos los teléfonos y correos, sin ocultar medios adicionales; el detalle también muestra las listas completas.
- `ContactInput` recibe `FirstNames`, `LastNames`, `Dni`, `Category` y las listas editables `Phones` y `Emails`. Las vistas permiten agregar/quitar filas en cliente y reindexan los campos después de cada cambio para enviar índices consecutivos, como `Input.Phones[0]` e `Input.Emails[0]`. Cada fila tiene etiqueta visible y un botón de quitar accesible por teclado con nombre específico. Si hay errores de validación, se conservan todas las filas y valores enviados, incluidos los vacíos necesarios para que el usuario corrija el formulario. El formulario de foto y su obligatoriedad en el alta corresponden al Sprint 5.
- `ContactCategory` reutiliza `Client`, `Provider` y `Both`, con etiquetas «Cliente», «Proveedor» y «Ambos». En el listado, «Todos» corresponde a un filtro vacío y «Ambos» es una opción explícita que devuelve solo esa categoría. Los filtros Cliente y Proveedor incluyen también las fichas `Both`.

## Comportamiento de los handlers

- **Listado.** `Q` busca por nombres, apellidos, nombre completo, DNI, teléfono o correo. El texto y la categoría se combinan. Los medios se buscan también por su valor normalizado. `HasFilters` permite distinguir entre «Todavía no hay contactos» y «No hay coincidencias».
- **Alta y edición.** El servidor exige nombres y apellidos, DNI de ocho dígitos ASCII y único, categoría válida y al menos un teléfono y un correo válidos. Acepta solo móviles peruanos con nueve dígitos nacionales que comienzan en 9, con o sin prefijo `+51`, y normaliza al formato E.164 `+519XXXXXXXX`. Rechaza duplicados normalizados dentro de la ficha y permite compartir un medio entre fichas. Los avisos por medios compartidos corresponden al Sprint 6. La ficha y sus medios se guardan como una unidad.
- **Validación.** Un POST inválido vuelve a mostrar la página con los valores ingresados. La vista usa `ModelState` para el resumen y los errores por campo o fila. Si SQLite detecta un conflicto de DNI al guardar, el error se asocia a `Input.Dni`.
- **Navegación.** Alta y edición exitosas redirigen al detalle. Una baja exitosa redirige al listado y muestra `StatusMessage`. Una ficha inexistente devuelve HTTP 404.

## Regla de teléfono aprobada

Se admiten solo teléfonos móviles peruanos. El número nacional debe tener nueve dígitos y comenzar en `9`; puede ingresarse con o sin `+51`. El valor normalizado se guarda en E.164 como `+519XXXXXXXX`. No se admiten teléfonos fijos ni números internacionales de otros países.
