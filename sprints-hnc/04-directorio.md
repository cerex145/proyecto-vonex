# Sprint 4 | Directorio de contactos

**Objetivo.** Gestionar fichas e identificar rápidamente a una persona o proveedor.

**Backlog.** P04 y P06. Requisitos R1 y R2, con la foto prevista para el Sprint 5.

## Reparto de trabajo

- **Copilot:** trabajar las vistas `.cshtml` y estilos después de acordar el contrato del PageModel; cubrir usabilidad, accesibilidad, estados vacío/error y filtros.
- **Codex:** implementar entidades/servicios necesarios, PageModels, CRUD, búsqueda, validación de servidor, transacción de ficha y medios, conflicto por DNI y pruebas.
- **la persona responsable:** aprobar normalización, formatos y reglas que afecten el alcance.

## Tareas

1. Crear listado y ficha de detalle. Implementar alta, edición y baja con confirmación.
2. Permitir búsqueda por nombre, DNI o medio de contacto. Añadir filtro de clientes y proveedores, con presencia en ambos filtros cuando corresponda.
3. Validar en servidor nombres, apellidos, DNI y al menos un teléfono y un correo. Admitir varios medios por ficha y normalizarlos.
4. Manejar la respuesta a un DNI duplicado tanto en el formulario como ante un conflicto de base. Guardar la ficha y sus medios como una unidad.
5. Revisar estados de error y vacío, navegación con teclado y consulta desde una pantalla pequeña.

## Aceptación

- [ ] Se crea, consulta, busca, edita y elimina un registro sintético.
- [ ] Una ficha guarda y vuelve a cargar varios teléfonos y correos.
- [ ] Se rechazan DNI inválidos o duplicados y fichas que carezcan de algún medio obligatorio.
- [ ] Los filtros incluyen a una ficha de categoría «Ambos» donde corresponde. La baja exige confirmación y funciona mediante POST protegido.

**Evidencia esperada.** Recorrido CRUD, búsqueda, filtros y casos negativos ejecutados en servidor.

**Commit sugerido.** `feat(sprint-4): implementar el directorio de contactos`

## Prompt

```text
Ejecuta solo el Sprint 4. Implementa un directorio legible con acciones de alta,
detalle, búsqueda, edición y baja. Incluye clasificación y filtros. Aplica en
servidor las reglas aprobadas y maneja conflictos por DNI único. Prueba más de
un teléfono y correo por ficha, altas inválidas, filtros y confirmación de baja.
Deja la obligación de fotografía para el Sprint 5 y documenta ese estado.
```
