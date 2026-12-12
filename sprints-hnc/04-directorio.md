# Sprint 4 | Directorio de contactos

**Objetivo.** Gestionar fichas e identificar rápidamente a una persona o proveedor.

**Backlog.** P04 y P06. Requisitos R1 y R2, con la foto prevista para el Sprint 5.

## Reparto de trabajo

- **Copilot:** trabajar las vistas `.cshtml` y estilos después de acordar el contrato del PageModel; cubrir usabilidad, accesibilidad, estados vacío/error y filtros.
- **Codex:** implementar entidades/servicios necesarios, PageModels, CRUD, búsqueda, validación de servidor, transacción de ficha y medios, conflicto por DNI y pruebas.
- **la persona responsable:** aprobar normalización, formatos y reglas que afecten el alcance.

## Propuesta de UX y contrato de presentación

**Dirección visual.** El directorio debe sentirse como un registro de trabajo para encontrar y mantener fichas, no como un dashboard promocional. No hay una guía de marca HNC disponible; esta paleta es una propuesta de interfaz, no una afirmación de colores oficiales.

- **Colores:** niebla `#F2F5F3` para el fondo; blanco `#FFFFFF` para superficies; tinta `#18323B` para texto; gris pizarra `#596B70` para texto secundario; petróleo `#0C6760` para acciones; ámbar `#E5B647` solo como indicador puntual, con texto oscuro.
- **Tipografía:** `system-ui`, con `Segoe UI` como primera alternativa de plataforma. Usar jerarquía por tamaño y peso, sin fuentes externas ni etiquetas en mayúsculas.
- **Estructura:** encabezado de página con título y acción primaria; búsqueda y filtros en una sola fila; tabla de lectura rápida en escritorio; en móvil, cada resultado pasa a una fila apilada con nombre, DNI, categoría y medios. Separar secciones con espacio y líneas finas, no con tarjetas repetidas.
- **Interacción y accesibilidad:** filtros por GET; alta, edición y baja con formularios etiquetados; baja en una confirmación explícita y POST protegido. Mantener foco visible, errores asociados a sus campos, resumen de validación y controles que se puedan usar con teclado.

```text
Escritorio
┌ Contactos                                      [Agregar contacto]
│ [Nombre, DNI, teléfono o correo________] [Todos ▾]
│
│ Nombre y apellidos | DNI      | Tipo       | Teléfonos y correos | Acciones
│ Ana Pérez          | 12345678 | Cliente    | ...                 | [Ver] [Editar]
│ Luis Rojas         | 87654321 | Ambos      | ...                 | [Ver] [Editar]
└

Móvil
┌ Ana Pérez
│ DNI: 12345678
│ Tipo: Cliente
│ Teléfonos y correos
│ [Ver] [Editar]
└
```

La tabla permite comparar registros y hace de la búsqueda la tarea principal; se descartan el hero de marketing, los paneles de métricas y la cuadrícula de tarjetas porque no ayudan a encontrar ni mantener contactos. En móvil se conserva la misma jerarquía como filas apiladas, sin ocultar el DNI o la categoría.

**Contrato de presentación.** Las rutas, propiedades y handlers acordados están en [`04-contrato-pagemodels.md`](04-contrato-pagemodels.md).

- El listado recibe filtros de texto y categoría por query string, además de resultados con identificador, nombres, apellidos, DNI, categoría y listas de teléfonos/correos. El texto busca en esos campos y conserva filtros al paginar si se incorpora paginación.
- Alta y edición reciben nombres, apellidos, DNI, categoría y listas editables de teléfonos y correos. La vista permite agregar o quitar filas, reindexa las listas y conserva todos los valores/errores al regresar con validaciones fallidas. No incluyen foto en este sprint.
- El detalle recibe la misma ficha y muestra todas sus vías de contacto; ofrece navegación a editar y a confirmar la baja.
- El filtro «Todos» no restringe por categoría; Cliente y Proveedor incluyen a las fichas `Both`; el filtro explícito «Ambos» devuelve solo las fichas `Both`.
- El listado de escritorio y la vista móvil muestran todos los teléfonos y correos, no solo el primer valor de cada lista.
- Los medios se validan y normalizan en el servidor según Sprint 2: se acepta solo móvil peruano de nueve dígitos iniciado en 9, con o sin `+51`, y se almacena como `+519XXXXXXXX`; el correo se recorta y se normaliza en minúsculas. Se exige al menos uno de cada tipo. Se permiten valores compartidos entre fichas; la detección de coincidencias será aviso del Sprint 6, no bloqueo.
- La persona responsable aprobó excluir teléfonos fijos y números de otros países. El contrato no prescribe servicios ni capas nuevas; la foto y su requisito de alta quedan para el Sprint 5.

## Tareas

1. Crear listado y ficha de detalle. Implementar alta, edición y baja con confirmación.
2. Permitir búsqueda por nombre, DNI o medio de contacto. Añadir filtro de clientes y proveedores, con presencia en ambos filtros cuando corresponda.
3. Validar en servidor nombres, apellidos, DNI y al menos un teléfono y un correo. Admitir varios medios por ficha y normalizarlos.
4. Manejar la respuesta a un DNI duplicado tanto en el formulario como ante un conflicto de base. Guardar la ficha y sus medios como una unidad.
5. Revisar estados de error y vacío, navegación con teclado y consulta desde una pantalla pequeña.

## Aceptación

- [x] Se crea, consulta, busca, edita y elimina un registro sintético.
- [x] Una ficha guarda y vuelve a cargar varios teléfonos y correos.
- [x] Se rechazan DNI inválidos o duplicados y fichas que carezcan de algún medio obligatorio.
- [x] Los filtros incluyen a una ficha de categoría «Ambos» donde corresponde. La baja exige confirmación y funciona mediante POST protegido.

**Evidencia esperada.** Recorrido CRUD, búsqueda, filtros y casos negativos ejecutados en servidor.

### Verificación del backend

```text
dotnet test tests/HncContacts.Tests/HncContacts.Tests.csproj
```

Las 13 pruebas ejecutaron los PageModels del contrato con datos sintéticos y migraciones sobre SQLite en memoria. Pasaron el alta y la lectura con todos los medios, la búsqueda por nombre completo, DNI, teléfono y correo, la combinación de filtros, las validaciones y la edición de las listas. También se comprobó que SQLite devuelve el conflicto de DNI al campo del formulario y conserva la ficha y sus medios anteriores ante un error. El handler GET de baja mantuvo la ficha y el handler POST eliminó la ficha y sus medios.

La integración de vistas quedó verificada en navegador; los resultados y el comando reproducible están abajo. La revisión personal de la persona responsable aún queda pendiente.

### Verificación de las vistas integradas

El proyecto compiló al ejecutar `dotnet test tests/HncContacts.Tests/HncContacts.Tests.csproj`: **13 pasaron, 0 fallaron**. La verificación de navegador se ejecutó en Chromium con una base SQLite temporal y la cuenta sintética `e2e@example.test`; el guion `tests/HncContacts.Tests/browser_check.py` usa las variables `HNC_TEST_EMAIL`, `HNC_TEST_PASSWORD` y, opcionalmente, `HNC_TEST_BASE_URL`.

| Caso | Resultado observado |
| --- | --- |
| Acceso y rutas | `/Contacts` redirigió a Identity sin sesión; con sesión, listado y alta respondieron HTTP 200. Detalle, edición y baja de un ID inexistente respondieron HTTP 404. |
| Formularios y antifalsificación | Crear, editar y eliminar funcionaron por POST. Un POST de baja sin token antifalsificación respondió HTTP 400 y no borró la ficha. |
| Filas y errores | Agregar y quitar filas reindexó los nombres de campos y conservó valores. Errores de DNI y teléfono aparecieron junto al campo correcto y el formulario conservó los datos ingresados. |
| Recorrido de directorio | Se creó una ficha con varios teléfonos y correos, se buscó por DNI con filtro «Ambos», se editó la lista de medios y se confirmó la baja. |
| Vista móvil | En viewport de 390 px, todos los campos y acciones se mostraron sin desbordamiento horizontal. No se registraron errores JavaScript de página. |

Para repetir el navegador, aprovisiona una cuenta sintética en una SQLite de prueba, exporta `HNC_TEST_EMAIL` y `HNC_TEST_PASSWORD` en la sesión local, y ejecuta:

```powershell
python .agents\skills\webapp-testing\scripts\with_server.py --server "dotnet run --project HncContacts.csproj --no-build --launch-profile https" --port 7167 -- python tests\HncContacts.Tests\browser_check.py
```

La contraseña de la cuenta de prueba se solicita al aprovisionarla y no se guarda en el repositorio. La revisión personal de la persona responsable aún queda pendiente.

### Revisión técnica posterior a la publicación

Se revisó de forma independiente el commit publicado `231c907` sin reescribirlo ni crear otro commit de Sprint 4. En ese estado, `dotnet test tests\HncContacts.Tests\HncContacts.Tests.csproj` pasó **13 de 13 pruebas**; el recorrido Chromium actualizado repitió los casos del directorio y pasó junto con las pruebas de fotografía del Sprint 5. No se encontraron bloqueos técnicos. La revisión y aceptación personal de la persona responsable siguen pendientes.

**Commit sugerido.** `feat(sprint-4): implementar el directorio de contactos`

## Prompt de backend ejecutado por Codex

```text
Implementa el backend del Sprint 4 según el contrato de
04-contrato-pagemodels.md. Implementa CRUD, búsqueda, filtros, validación del
servidor, transacción de ficha y medios, conflicto por DNI y pruebas. No
modifiques vistas .cshtml ni estilos; Copilot los trabajará una vez que
comuniques que los PageModels y handlers del contrato están implementados. Aplica
la política telefónica aprobada en el contrato (solo móviles peruanos de nueve
dígitos iniciados en 9, normalizados a +519XXXXXXXX).
Prueba varios teléfonos y correos, valores inválidos, filtros con Both y baja
confirmada mediante POST. Deja la foto para el Sprint 5 y documenta desviaciones.
```
