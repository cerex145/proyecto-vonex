# Sprint 3 | Acceso y sesión persistente

**Objetivo.** Permitir la entrada de usuarios registrados y conservar su sesión al reabrir el navegador.

**Backlog.** P03. Requisitos R3 y R4.

## Reparto de trabajo

- **Copilot:** revisar requisitos de acceso, proponer criterios de persistencia/cierre y revisar el diff y los casos negativos; no cambiar los manejadores de Identity mientras Codex los implementa.
- **Codex:** dueño de la implementación: limitar registro público según el enunciado, aprovisionar usuario de prueba, configurar cookies y Data Protection, antifalsificación, bloqueo de páginas y pruebas de acceso/salida.
- **la persona responsable:** decidir la política de expiración y aprobar el comportamiento esperado de sesión.

## Tareas

1. Habilitar un comando o flujo documentado para crear el usuario de prueba sin almacenar credenciales en Git. Por defecto, no exponer registro público: las cuentas las provisiona una persona autorizada; cambiar esta decisión solo si el enunciado original lo exige.
2. Usar Identity para gestionar contraseñas y autenticación. Establecer la protección por defecto para páginas privadas.
3. Configurar cookie persistente. Explicar su expiración, conservar las claves de Data Protection entre reinicios/despliegues compatibles y documentar el mecanismo de cierre. Distinguir el cierre de la cookie del navegador de la revocación en servidor de una cookie copiada.
4. Configurar las garantías de cookies y antifalsificación. Limitar intentos de acceso y usar mensajes de error que cuiden los datos de las cuentas.

## Aceptación

- [ ] Un usuario anónimo es redirigido al acceso y las credenciales incorrectas son rechazadas.
- [ ] No se puede crear una cuenta desde registro público, salvo que el enunciado original lo exija y la decisión quede justificada; la cuenta de prueba se aprovisiona por el flujo documentado.
- [ ] La sesión continúa al recargar y al reabrir el navegador con el almacenamiento de cookies conservado.
- [ ] Una comprobación reproducible cubre el escenario de regresar al día siguiente y sobrevivir a un reinicio compatible de la aplicación, o documenta el límite de la simulación.
- [ ] Cerrar sesión impide que esa cookie del navegador consulte páginas privadas. No afirmar revocación de cookies copiadas si no se implementa en servidor. Los POST protegidos requieren su token antifalsificación.

**Evidencia esperada.** Recorrido de acceso, reapertura y cierre, configuración de sesión revisable y creación reproducible de una cuenta de prueba.

**Commit sugerido.** `feat(sprint-3): proteger el directorio con sesiones persistentes`

## Prompt

```text
Ejecuta solo el Sprint 3. Implementa acceso privado con Identity y una forma
reproducible de crear una cuenta de prueba. Implementa y documenta la sesión
persistente, sus límites y el cierre. Verifica acceso anónimo, contraseña
incorrecta, reapertura del navegador, cierre y antifalsificación. Registra los
resultados observados y aplica la Definición de Terminado.
```
