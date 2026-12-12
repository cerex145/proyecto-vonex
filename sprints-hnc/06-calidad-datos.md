# Sprint 6 | Calidad de datos y bitácora

**Objetivo.** Advertir coincidencias útiles y responder quién modificó cada ficha.

**Backlog.** P07 y P08. Requisito R7 y refuerzo de R2 y R4.

## Reparto de trabajo

- **Copilot:** revisar que eventos y avisos no filtren PII; definir criterios y ajustar la vista privada de coincidencias e historial.
- **Codex:** implementar normalización, detección de medios compartidos, exclusión de autocoincidencias, unicidad de DNI, auditoría transaccional y pruebas.
- **la persona responsable:** aceptar los campos exactos de auditoría y validar que la mejora aporte valor a la sustentación.

## Tareas

1. Consultar teléfonos y correos normalizados de otras fichas. Mostrar un aviso por medio compartido, conservando el guardado para casos legítimos.
2. Mantener la unicidad estricta de DNI y excluir la propia ficha al calcular coincidencias en edición.
3. Registrar altas, cambios y bajas con operador, hora, acción e identificador de ficha. Guardar el evento y el cambio de datos en la misma transacción.
4. Mostrar la bitácora en una vista privada consultable. Excluir valores personales de los eventos.

## Contrato de privacidad y consulta

- El detalle calcula solo si existen coincidencias por teléfono o correo normalizado, excluyendo el ID de la ficha actual. El aviso no enumera medios ni identifica otras fichas y no bloquea el guardado.
- Cada evento conserva `ActorUserId`, `ContactIdReference`, `Action` y `OccurredAtUtc`. La referencia no tiene clave foránea al contacto, así que permanece tras la baja. No se copian DNI, nombres, teléfonos, correos ni fotos al evento.
- La bitácora muestra el ID opaco del operador, la fecha UTC, la acción y la referencia de ficha. Es privada y presenta 50 eventos por página, en orden UTC e ID descendente.

## Aceptación

- [x] Dos fichas diferentes con un teléfono o correo equivalente se guardan y generan un aviso genérico. Una ficha sola queda libre de la advertencia de autocoincidencia.
- [x] El DNI duplicado conserva el bloqueo.
- [x] Altas, cambios y bajas exitosos generan eventos en la misma transacción. Una validación fallida carece de evento de éxito.
- [x] El evento de baja sigue disponible y los eventos excluyen DNI, correo, teléfono y foto.
- [x] La bitácora requiere autenticación y pagina los eventos sin perder los registros anteriores.

**Evidencia esperada.** Dos fichas relacionadas por un medio compartido, una mutación exitosa y una rechazada, y una consulta de historial después de una baja.

## Verificación del incremento

`dotnet test tests\HncContacts.Tests\HncContacts.Tests.csproj` compiló la aplicación y ejecutó 21 pruebas: **21 pasaron, 0 fallaron**. Se cubrieron coincidencias por valores normalizados y exclusión de autocoincidencias, bloqueo de DNI duplicado, atomicidad de altas/cambios/bajas ante fallo de auditoría, persistencia del evento tras eliminar la ficha y paginación con desempate por ID.

El recorrido Chromium de `tests\HncContacts.Tests\browser_check.py` pasó con una SQLite temporal y una cuenta sintética. Verificó la protección anónima del historial y de las fotos, aviso genérico sin valores ni identidad ajena, creación de medios equivalentes, acciones de bitácora, conservación de la referencia después de la baja, búsqueda/filtros, antifalsificación, flujos de foto y diseño móvil sin desbordamiento ni errores JavaScript. La base, la cuenta y los procesos de prueba temporales se limpiaron.

La auditoría técnica cruzada no encontró bloqueos: Codex revisó las vistas y Copilot revisó el backend. La revisión y aceptación personal de la persona responsable siguen pendientes.

**Commit sugerido.** `feat(sprint-6): detectar coincidencias y registrar cambios`

## Prompt

```text
Ejecuta solo el Sprint 6. Añade el aviso de medios compartidos y la bitácora
privada. Normaliza antes de comparar, excluye la ficha que se edita y conserva
el bloqueo por DNI. Registra eventos mínimos con las escrituras exitosas en la
misma transacción. Prueba coincidencia, autocoincidencia, una escritura rechazada
y la permanencia del evento después de eliminar la ficha.
```
