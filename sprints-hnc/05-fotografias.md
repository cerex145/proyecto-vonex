# Sprint 5 | Fotografías privadas

**Objetivo.** Completar la ficha con una foto validada y accesible únicamente desde una sesión autorizada.

**Backlog.** P05. Requisitos R1 y R4.

## Reglas aprobadas

- Admitir únicamente JPEG y PNG.
- Limitar el archivo a 5 MiB (5 × 1024 × 1024 bytes) y cada dimensión a 2048 píxeles.
- Validar el contenido real mediante decodificación; no confiar en el nombre ni en el tipo MIME enviado por el navegador.
- Exigir la foto al crear una ficha. Al editar, conservar la existente si no se selecciona otra.
- Guardar el contenido como BLOB en la relación uno-a-uno existente de SQLite, fuera de `wwwroot`.

## Reparto de trabajo

- **Copilot:** definir y revisar el flujo del formulario, mensajes de error, accesibilidad y estados de imagen; comprobar que la vista no exponga rutas privadas.
- **Codex:** implementar validación por contenido/decodificación, límites, persistencia BLOB, reemplazo consistente y endpoint autenticado con pruebas de acceso y archivos negativos.
- **la persona responsable:** aprobó JPEG/PNG, 5 MiB y 2048 × 2048 píxeles.

## Tareas

1. Exigir una foto en el alta. Permitir conservar la foto existente o reemplazarla al editar.
2. Aceptar JPEG y PNG con límites explícitos de bytes y dimensiones. Validar el formato por contenido y decodificación completa, aplicar la orientación y reencodificar para eliminar metadatos.
3. Guardar la foto en SQLite y servirla mediante una ruta autenticada, sin caché y con protección contra MIME sniffing.
4. Mantener consistente la ficha ante fallos al reemplazar la foto y eliminar la imagen al dar de baja el contacto.

## Aceptación

- [x] Un alta sin foto se rechaza. JPEG y PNG válidos que respetan tamaño y dimensiones se visualizan.
- [x] Se rechazan contenido falso, archivo truncado, archivos mayores de 5 MiB y dimensiones que exceden 2048 píxeles.
- [x] Se verifican reemplazo, conservación ante fallo y persistencia tras recarga.
- [x] Un usuario anónimo queda fuera del endpoint de fotos y una foto eliminada deja de estar disponible.

**Evidencia esperada.** Pruebas de carga normal y negativa, verificación de la ruta protegida y comprobación de la baja.

## Verificación del incremento

`dotnet test tests\HncContacts.Tests\HncContacts.Tests.csproj` compiló la aplicación y ejecutó 17 pruebas: **17 pasaron, 0 fallaron**. Se validaron JPEG y PNG por decodificación, formato falso, archivos truncados, contenido mayor de 5 MiB, dimensión de 2049 píxeles, conservación ante error, reemplazo y baja en SQLite.

El recorrido Chromium de `tests\HncContacts.Tests\browser_check.py` pasó con una SQLite temporal y una cuenta sintética. Verificó la redirección anónima, la ruta de foto protegida y `no-store`, el alta obligatoria, rechazo de contenido falso, visualización, conservación al editar sin reemplazo, reemplazo, baja, antifalsificación, regresión del CRUD/filtros/filas y diseño móvil sin desbordamiento ni errores JavaScript. El servidor se inició con el perfil normal `https`; se limpiaron la base, la cuenta y la captura temporales.

La auditoría técnica cruzada no encontró bloqueos: Codex revisó las vistas y Copilot revisó el backend. La aceptación y revisión personal de la persona responsable siguen pendientes.

**Commit sugerido.** `feat(sprint-5): incorporar fotografías privadas`

## Prompt

```text
Ejecuta solo el Sprint 5. Integra la foto obligatoria al alta y el reemplazo
opcional en edición. Usa JPEG y PNG con límites explícitos, valida el contenido
real y sirve las fotos solo desde una ruta autenticada. Prueba un archivo válido,
uno engañoso, uno fuera de límite, el acceso anónimo y la baja. Explica en qué
orden se valida, se guarda y se recupera la imagen.
```
