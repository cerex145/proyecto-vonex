# Sprint 7 | Verificación, sustentación y entrega

**Objetivo.** Reproducir el proyecto desde cero y preparar los materiales que la persona responsable revisará antes de enviarlos.

**Backlog.** P09. Revisión de R1–R7.

## Reparto de trabajo

- **Copilot:** revisar requisitos contra evidencia, README, matriz de resultados y lista de sustentación; distinguir con claridad lo probado por agentes y lo que revisó la persona responsable.
- **Codex:** ejecutar instalación limpia y pruebas, corregir defectos dentro del sprint y preparar/inspeccionar el ZIP sin bases, secretos ni artefactos.
- **la persona responsable:** realizar la revisión humana final, decidir qué publicar y enviar personalmente el formulario.

## Tareas

1. Instalar y migrar desde una copia limpia. Crear una cuenta utilizando el README y probar los flujos completos.
2. Completar la matriz de verificación con evidencia de sesión, cierre, CRUD, validaciones, reproducción de duplicados, fotos, autorización, avisos y bitácora. Corregir fallos y repetir las pruebas afectadas.
3. Completar el README de instalación, reglas, arquitectura, seguridad, sesión, experiencia real con Codex y mejoras futuras. Documentar un caso real de una propuesta de IA corregida o descartada.
4. Preparar una revisión humana con preguntas de sustentación. Registrar qué revisó efectivamente la persona responsable después de su comprobación.
5. Formar el ZIP desde el commit de entrega. Inspeccionar su contenido y comprobar el tamaño.
6. Reservar el bloque de publicación y carga para la persona responsable. Verificar con él que el enlace y el ZIP corresponden a la misma versión.

## Aceptación

- [ ] Las instrucciones funcionan en una copia limpia con base y usuario nuevos.
- [ ] La matriz de pruebas registra resultados observados y distingue pruebas del agente y revisión humana.
- [ ] El README y `AGENTS.md` quedan en el repositorio de entrega, con un historial legible de un commit por sprint.
- [ ] El ZIP pesa hasta 100 MB y excluye dependencias, secretos, bases, fotos de prueba y resultados de compilación.
- [ ] la persona responsable puede defender las decisiones y aprueba lo que publicará. El último paso se completa con el repositorio público y el ZIP en el formulario, usando el correo de postulación.

## Preguntas para practicar

- ¿Qué hace única una ficha y qué pasa si dos altas intentan guardar el mismo DNI?
- ¿Dónde se guarda la sesión, cómo persiste y qué ocurre al cerrar sesión?
- ¿Cómo validas la foto y qué impide acceder a ella sin autenticarse?
- ¿Por qué un medio compartido admite aviso, mientras un DNI duplicado bloquea?
- ¿Qué propuso Codex, qué cambiaste tú y con qué evidencia verificaste el resultado?

**Evidencia esperada.** Instalación limpia, matriz reproducible, README, listado del ZIP, hash del commit y registro de revisión personal.

## Registro de verificación

| Verificación | Resultado observado | Estado |
| --- | --- | --- |
| Reproducción del commit de Sprint 6 | Codex extrajo `git archive` del commit `89ebdfc0aada729dcf5e3c595f305294b9874142` sin clone/worktree. Con .NET SDK 10.0.405 y EF tools 10.0.16, restore, tool restore y build terminaron correctamente (0 advertencias, 0 errores); 21 pruebas pasaron y la migración creó una SQLite nueva. | Pasó en la copia limpia |
| Flujos de navegador y bitácora | `browser_check.py` pasó en Chromium con cuenta y datos sintéticos, tanto en la verificación de Codex en la copia limpia como en la ejecución de Copilot. Codex verificó aparte 51 eventos: 50 en la primera página y 1 en la segunda, orden estable por ID, redirección anónima y operador opaco sin correo. | Pasó en la copia limpia |
| Archivo preliminar | El archivo extraído del commit de Sprint 6 produjo un ZIP de 144 archivos y 2 014 582 bytes; SHA interno y CRC válidos, sin bases, secretos ni binarios por rutas. No es el ZIP final de entrega. | Pasó como ensayo |
| Sesión, cierre y bloqueo | En una prueba separada de la copia limpia se comprobaron aprovisionamiento y duplicado de cuenta, rutas de registro GET 404/POST 405, redirección anónima, error genérico, bloqueo tras cinco fallos, POST sin token 400, reapertura de Chromium y reinicio del servidor con cookie vigente, logout con token y validez de una copia sintética previa. El primer runner usó un selector inglés inexistente; al usar `Cerrar sesión`, la repetición pasó sin cambios de aplicación. La ejecución duró segundos; no se esperaron 24 horas. | Pasó, con límite temporal documentado |
| README y matriz final | README incluye instalación, aprovisionamiento, reglas, cookies, Data Protection, prueba Chromium aislada y una corrección real de IA. Codex cotejará las instrucciones desde el commit final publicado; su resultado se registra en el handoff. | Cotejo del SHA final tras push |
| ZIP de entrega | Se crea fuera del repositorio desde el SHA publicado de Sprint 7. El handoff informará cantidad, tamaño, SHA-256, CRC y revisión de contenido. | Se inspecciona después del push |
| Revisión personal y envío | La persona responsable debe revisar el resultado y completar personalmente el formulario. | Pendiente de la persona responsable |

## Matriz de requisitos

| Requisito | Evidencia automatizada observada por agentes | Revisión personal |
| --- | --- | --- |
| R1 · Contactos | `ContactPageTests` y `browser_check.py`: alta, detalle, edición, baja, medios y foto. | Pendiente |
| R2 · Reglas | Pruebas de DNI único, normalización, medios mínimos, foto inválida y medios compartidos; aviso no bloqueante. | Pendiente |
| R3 · Sesión | Copia limpia: aprovisionamiento, inicio, bloqueo, persistencia tras reabrir navegador/reiniciar servidor y cierre. No se midieron 24 horas. | Pendiente |
| R4 · Seguridad | Redirección anónima, fotos y bitácora protegidas, antifalsificación, no-cache, bitácora sin datos de ficha y cookies documentadas. | Pendiente |
| R5 · Monolito y base | Restore/build limpios, herramientas EF, migración sobre SQLite nueva y prueba completa. | Pendiente |
| R6 · Agentes y Git | `AGENTS.md` versionado y commits dedicados de Sprint 1–6; el commit 7 se registra en el handoff final. | Pendiente |
| R7 · Propuesta propia | Se documenta el descarte de materializar valores compartidos cuando la vista solo requiere un booleano. | Pendiente |

La columna de revisión personal permanece pendiente: los resultados de Copilot y Codex no equivalen a aceptación de la persona responsable.

## Procedimiento breve para repetir la sesión

Usa la SQLite temporal y la cuenta `example.test` del procedimiento Chromium en el README; no uses la base de desarrollo, cookies ni credenciales reales.

1. Abre Chromium con un perfil nuevo, inicia sesión y verifica `/Contacts`. En DevTools observa únicamente la fecha de expiración de `__Host-HncContacts`; no exportes ni guardes el valor.
2. Cierra Chromium por completo, detén y reinicia el servidor con la misma base, usuario del sistema y configuración de Data Protection. Reabre el mismo perfil y verifica el acceso y que la expiración de la cookie no haya cambiado.
3. Usa «Cerrar sesión» y vuelve a `/Contacts`; debe redirigir a Identity. La aplicación elimina la cookie del navegador, pero no revoca copias válidas en el servidor.
4. Con la cuenta sintética, falla cinco inicios seguidos y prueba inmediatamente la contraseña correcta; el bloqueo temporal debe seguir activo.
5. Envía un POST protegido sin token antifalsificación y comprueba HTTP 400. No repitas la prueba en una cuenta real.

La verificación automatizada cubrió bloqueo, persistencia al reabrir el navegador y reiniciar el servidor, cierre y antifalsificación. También comprobó una copia sintética previa de la cookie, mantenida en memoria local; no se exportó. La comprobación de la expiración visible en DevTools queda descrita para repetición manual. La prueba duró segundos y no sustituye una espera real de 24 horas o siete días.

## Trazabilidad de commits

| Sprint | Commit verificado |
| --- | --- |
| 1 · Planificación | `aa2edb0` |
| 2 · Arquitectura | `28f8a8c` |
| 3 · Acceso | `9c0aec0` |
| 4 · Directorio | `231c907` |
| 5 · Fotografías | `4d35083` |
| 6 · Calidad y bitácora | `89ebdfc0aada729dcf5e3c595f305294b9874142` |
| 7 · Entrega | SHA del commit de cierre en el handoff final |

**Commit sugerido.** `test(sprint-7): verificar sesión y preparar entrega`

## Prompt

```text
Ejecuta solo el Sprint 7. Prueba desde una copia limpia y corrige fallos dentro
del alcance. Completa el README y registra verificación reproducible. Describe
la intervención real de Codex, con evidencia, y deja para mí la revisión personal
que HNC exige. Prepara preguntas de sustentación y un ZIP del commit de entrega.
Inspecciona su contenido y tamaño. Deja el repositorio y ZIP listos para mi
aprobación antes de publicación o envío.
```
