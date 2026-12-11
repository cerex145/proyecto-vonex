# Sprint 5 | Fotografías privadas

**Objetivo.** Completar la ficha con una foto validada y accesible únicamente desde una sesión autorizada.

**Backlog.** P05. Requisitos R1 y R4.

## Reparto de trabajo

- **Copilot:** definir y revisar el flujo del formulario, mensajes de error, accesibilidad y estados de imagen; comprobar que la vista no exponga rutas privadas.
- **Codex:** implementar validación por contenido/decodificación, límites, persistencia BLOB, reemplazo consistente y endpoint autenticado con pruebas de acceso y archivos negativos.
- **la persona responsable:** aprobar límite y tipos admitidos si el enunciado original no los especifica.

## Tareas

1. Exigir una foto en el alta. Permitir conservar la foto existente o reemplazarla al editar.
2. Aceptar JPEG y PNG con límites explícitos de bytes y dimensiones. Validar el formato por contenido y decodificación, y valorar reencodificar para eliminar metadatos.
3. Guardar la foto en SQLite o en almacenamiento privado según la decisión del Sprint 2. Servirla mediante una ruta autenticada y controlar la caché.
4. Mantener consistente la ficha ante fallos al reemplazar la foto y eliminar la imagen al dar de baja el contacto.

## Aceptación

- [ ] Un alta sin foto se rechaza. JPEG y PNG válidos se visualizan.
- [ ] Se rechazan contenido falso, archivo truncado y límites excedidos.
- [ ] Se verifican reemplazo, conservación ante fallo y persistencia tras recarga.
- [ ] Un usuario anónimo queda fuera del endpoint de fotos y una foto eliminada deja de estar disponible.

**Evidencia esperada.** Pruebas de carga normal y negativa, verificación de la ruta protegida y comprobación de la baja.

**Commit sugerido.** `feat(sprint-5): incorporar fotografías privadas`

## Prompt

```text
Ejecuta solo el Sprint 5. Integra la foto obligatoria al alta y el reemplazo
opcional en edición. Usa JPEG y PNG con límites explícitos, valida el contenido
real y sirve las fotos solo desde una ruta autenticada. Prueba un archivo válido,
uno engañoso, uno fuera de límite, el acceso anónimo y la baja. Explica en qué
orden se valida, se guarda y se recupera la imagen.
```
