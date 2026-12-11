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

## Aceptación

- [ ] Dos fichas diferentes con un teléfono o correo equivalente se guardan y generan un aviso. Una ficha sola queda libre de la advertencia de autocoincidencia.
- [ ] El DNI duplicado conserva el bloqueo.
- [ ] Altas, cambios y bajas exitosos generan eventos. Una validación fallida carece de evento de éxito.
- [ ] El evento de baja sigue disponible y los eventos excluyen DNI, correo, teléfono y foto.

**Evidencia esperada.** Dos fichas relacionadas por un medio compartido, una mutación exitosa y una rechazada, y una consulta de historial después de una baja.

**Commit sugerido.** `feat(sprint-6): detectar coincidencias y registrar cambios`

## Prompt

```text
Ejecuta solo el Sprint 6. Añade el aviso de medios compartidos y la bitácora
privada. Normaliza antes de comparar, excluye la ficha que se edita y conserva
el bloqueo por DNI. Registra eventos mínimos con las escrituras exitosas en la
misma transacción. Prueba coincidencia, autocoincidencia, una escritura rechazada
y la permanencia del evento después de eliminar la ficha.
```
