# Plan Scrum para la prueba

## Objetivo del producto

Al terminar, una persona autorizada puede gestionar los clientes y proveedores de su empresa desde un directorio centralizado, con controles de acceso, prevención de duplicados y trazabilidad de los cambios.

la persona responsable prioriza el alcance, toma las decisiones de producto y acepta el resultado. Se usa una adaptación individual de Scrum, con ciclos breves. Cada ciclo selecciona el objetivo, verifica un incremento y deja un ajuste para el siguiente. [Guía oficial de Scrum](https://scrumguides.org/scrum-guide.html)

### Responsabilidades con Codex y el asistente

| Responsable | Trabajo principal | Límite |
| --- | --- | --- |
| la persona responsable | Priorizar, aprobar reglas y decisiones, revisar personalmente el código y autorizar publicación y envío | La revisión del agente no sustituye su aceptación |
| Asistente (analista/Scrum) | Trazabilidad de requisitos, backlog y criterios; revisar arquitectura, UX/accesibilidad de Razor y evidencia de pruebas; mantener la documentación del plan | No cambia contratos de backend sin acordarlos primero con Codex y la persona responsable |
| Codex | Implementar dominio, persistencia/migraciones, Identity, autorización, validación de archivos, auditoría y pruebas; exponer contratos claros a las páginas | No decide reglas de negocio ni publica/envía por cuenta de la persona responsable |

Para evitar conflictos, acuerden primero el contrato de datos y los criterios de aceptación. Codex completa la lógica y los manejadores de página antes de que el asistente ajuste las vistas `.cshtml` y estilos; no trabajen simultáneamente sobre los mismos archivos. Cada incremento se revisa antes de integrarlo.

### Reparto por sprint y estado

| Sprint | Copilot | Codex | Estado |
| --- | --- | --- | --- |
| 1 · Planificación | Preparó el contexto, backlog, criterios y `AGENTS.md` | No tiene trabajo pendiente; leer el plan y no rehacerlo | Cerrado: `aa2edb0` |
| 2 · Arquitectura | Definió y revisó el esquema, scaffold y evidencia | No tiene trabajo pendiente; continuar desde el código existente | Cerrado: `28f8a8c` |
| 3 · Acceso | Criterios, revisión de seguridad y aceptación del flujo | Implementar Identity, altas autorizadas, cookies, antifalsificación y pruebas | Implementado en `9c0aec0`; pendiente revisión humana y verificación real a 24 h |
| 4 · Directorio | Revisar contrato; vistas Razor, UX y accesibilidad tras implementar backend | Dominio, PageModels, CRUD, búsqueda, reglas de servidor y pruebas | Implementación y pruebas técnicas completas; auditoría independiente sin bloqueos; pendiente revisión humana |
| 5 · Fotografías | Formulario, estados de interfaz y revisión del flujo privado | Validación del archivo, almacenamiento, endpoint autorizado y pruebas | Implementación y pruebas técnicas completas; auditoría cruzada sin bloqueos; pendiente revisión humana |
| 6 · Calidad y bitácora | Criterios de privacidad y vista de avisos/historial | Normalización, detección, escrituras transaccionales y pruebas | Implementación y pruebas técnicas completas; auditoría cruzada sin bloqueos; pendiente revisión humana |
| 7 · Entrega | Revisión integral, README/evidencia y lista de aceptación humana | Reproducción limpia, correcciones y preparación del ZIP | Verificación, README y matriz completados; falta commit dedicado y ZIP desde el SHA publicado. Revisión humana y envío siguen pendientes |

la persona responsable aprueba decisiones y resultados en todos los sprints. El reparto no autoriza a Codex a publicar o enviar la entrega.

## Backlog priorizado

| Prioridad | Historia | Aceptación resumida | Sprint |
| --- | --- | --- | --- |
| Imprescindible | P01 · Traducir el enunciado a criterios | Cada requisito tiene evidencia prevista y un sprint responsable | 1 |
| Imprescindible | P02 · Ejecutar el monolito con una base nueva | Compila y las migraciones crean el esquema documentado | 2 |
| Imprescindible | P03 · Acceder con una cuenta registrada | La sesión sobrevive a reabrir el navegador y se invalida al salir | 3 |
| Imprescindible | P04 · Administrar fichas y sus medios | CRUD y búsqueda completos. Reglas del servidor e índice único de DNI | 4 |
| Imprescindible | P05 · Administrar fotos privadas | JPEG y PNG válidos. Lectura autenticada y rechazo de archivos engañosos | 5 |
| Mejora de bajo costo | P06 · Clasificar clientes y proveedores | El filtro incluye correctamente los registros de ambas categorías | 4 |
| Mejora priorizada | P07 · Verificar coincidencias | Los medios compartidos generan aviso y el DNI duplicado se bloquea | 6 |
| Mejora priorizada | P08 · Consultar la bitácora | Las escrituras dejan eventos sin valores personales duplicados | 6 |
| Imprescindible | P09 · Reproducir y sustentar la entrega | Arranque limpio, matriz de pruebas, README, ZIP y revisión personal | 7 |

Protege primero el mínimo de HNC. Si el tiempo se acorta, recorta el alcance de las mejoras antes de comprometer la verificación, la revisión humana o el envío. El bloque estimado de desarrollo suma **13 h 15 min**, más un margen independiente para revisión personal, publicación y carga en el formulario.

## Cadencia y cierre

1. **Planificación.** Elige el objetivo, confirma el criterio de aceptación y desglosa las tareas del sprint.
2. **Inspección de avance.** Revisa cambios y bloqueos a mitad del ciclo. Ajusta las tareas según el objetivo.
3. **Revisión.** Demuestra el incremento con datos sintéticos y registra cómo reproducir el resultado.
4. **Retrospectiva.** Anota una mejora concreta para el ciclo siguiente.
5. **Commit.** Revisa el diff y registra un commit descriptivo por sprint ejecutado. Deja constancia de lo verificado y de los pendientes. Conserva el historial original.

### Definición de terminado

- El incremento cumple los criterios de su archivo y deja evidencia que otra persona puede repetir.
- Si hay código, el proyecto compila. Si cambia el esquema, las migraciones se aplican en una base limpia.
- Se verifican las reglas de servidor y el control de acceso que toque en ese sprint, incluidos casos negativos.
- El diff, el commit y los ejemplos excluyen secretos, registros reales y dependencias instaladas.
- Los cambios generados por el agente, las pruebas ejecutadas y la revisión de la persona responsable quedan identificados por separado.

### Formato de cierre

| Campo | Qué registrar |
| --- | --- |
| Resultado | Qué se puede hacer ahora |
| Evidencia | Comando o recorrido y resultado observado |
| Decisión | Opción elegida y motivo |
| IA y revisión humana | Qué produjo el agente, qué verificó y qué revisó la persona responsable |
| Mejora siguiente | Un ajuste de la retrospectiva |
| Git | Mensaje y hash del commit real |

## Prompt base para un chat nuevo

```text
Ayúdame como facilitador Scrum y colaborador técnico en la prueba de HNC
para Practicante de desarrollo de software con IA.

Lee sprints-hnc/00-contexto.md, sprints-hnc/00-plan-scrum.md y el archivo del
sprint que te indique. Usa el enunciado original cuando haga falta aclarar
un requisito. Trabaja únicamente el sprint que te pida y conserva el alcance
de un monolito sencillo de explicar. Si pido planificación, prepara solo
documentación Markdown.

Presenta el objetivo, el Sprint Backlog y los criterios de aceptación. Si te
pido ejecutar el sprint, registra decisiones, verifica los casos de su archivo
y cierra con evidencia reproducible, una mejora para el siguiente ciclo y un
commit descriptivo con los cambios reales. Conserva el historial.

Usa datos sintéticos. Identifica con honestidad qué hizo Codex, qué verificó
el agente y qué queda para mi revisión. La revisión humana, la autorización para
publicar y el envío del formulario corresponden a la persona responsable.
```
