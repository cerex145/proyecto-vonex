# Sprint 1 | Descubrimiento y planificación

**Objetivo.** Llegar a un alcance defendible y a un backlog que permita verificar cada requisito.

**Backlog.** P01. Requisitos R1–R7.

**Fuente provisional.** la persona responsable autorizó usar `00-contexto.md` como resumen de trabajo. El enunciado original no está incluido ni cotejado; si se obtiene, revisar diferencias antes de la entrega y actualizar el alcance sin afirmar que el Word ya fue verificado.

## Reparto de trabajo

- **Copilot:** preparó el resumen, la trazabilidad, el backlog y las instrucciones de agentes; dejó indicada la limitación del enunciado original.
- **Codex:** no tiene tareas pendientes en este sprint; debe leer el plan y continuar desde el estado existente, sin volver a generar los documentos.
- **la persona responsable:** aprobó usar el resumen como fuente provisional y conserva la aceptación final.

## Tareas

1. Revisar `00-contexto.md` y su trazabilidad R1–R7. Tratar el resumen como provisional y dejar constancia de que el original no se cotejó.
2. Ordenar el backlog por utilidad y riesgo. Reservar tiempo para revisión humana y envío.
3. Usar `sawfish` como único repositorio canónico y versionar allí este paquete de planificación y `AGENTS.md`, con convenciones, límites de alcance, datos sintéticos y evidencia requerida.
4. Preparar una demostración del plan y ajustar el arranque. No iniciar cambios en `ghostshark`; cotejar el enunciado original antes de implementar.

## Aceptación

- [x] Las seis pistas y la propuesta propia tienen trazabilidad a los sprints.
- [x] El backlog distingue el mínimo de HNC y las mejoras.
- [x] El plan identifica entregables, plazo, criterios de cierre y responsabilidad de la revisión humana.
- [x] Las instrucciones del agente se pueden seguir desde un chat nuevo.
- [x] `sawfish` es el único repositorio canónico y el plan está versionado antes del primer incremento de código.

**Evidencia esperada.** Backlog y tabla de requisitos revisados. Instrucciones del agente versionadas cuando comience el trabajo.

**Commit sugerido.** `docs(sprint-1): definir alcance y backlog`

## Prompt

```text
Ejecuta solo el Sprint 1. Revisa la convocatoria, el enunciado y el plan inicial.
Refina las historias para que cada requisito tenga criterios de aceptación y
evidencia prevista. Ordena el alcance por prioridad y confirma los entregables
y el margen de revisión. Prepara las instrucciones del agente en Markdown.
Cierra conforme al plan Scrum y deja un commit de documentación cuando el sprint
se ejecute en el repositorio de trabajo autorizado.
```
