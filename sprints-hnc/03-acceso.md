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

- [x] Un usuario anónimo es redirigido al acceso y las credenciales incorrectas son rechazadas.
- [x] El registro público está deshabilitado y la cuenta de prueba se aprovisiona por consola.
- [x] La sesión continúa al recargar y al reabrir Chromium con el mismo perfil.
- [x] La sesión sobrevivió a un reinicio compatible de la aplicación y conservó la fecha de vencimiento. La comprobación fue inmediata y el escenario del día siguiente queda descrito en el recorrido.
- [x] El cierre elimina la cookie de ese navegador y el acceso vuelve a exigir autenticación. Los POST de entrada y salida sin token reciben HTTP 400.

## Aprovisionar y ejecutar

Una persona con acceso a la consola del servidor y permisos de escritura sobre SQLite puede crear la cuenta. Desde la raíz del proyecto, después de restaurar paquetes y herramientas, ejecuta:

```powershell
dotnet tool run dotnet-ef -- database update
dotnet run --project HncContacts.csproj -- provision-user prueba@example.test
dotnet dev-certs https --trust
dotnet run --project HncContacts.csproj --launch-profile https
```

El comando pide la contraseña y su confirmación en la terminal sin mostrar lo escrito. Elige una contraseña que cumpla las reglas de Identity e introdúcela solo en esos campos. Identity guarda su hash en SQLite y la cuenta queda confirmada por el operador. Usa la misma conexión de base de datos al aprovisionar y ejecutar. El comando termina con un error si el correo ya está registrado.

Abre `https://localhost:7167/` e inicia sesión con el correo aprovisionado. En un equipo de prueba compartido, usa un perfil de navegador de prueba.

## Decisiones de acceso y sesión

- Las páginas Razor de la aplicación requieren una cuenta por defecto. Se permite mostrar el acceso y la página de error sin sesión. El apartado «Lo mínimo esperado» del Word original reserva el acceso a usuarios registrados y deja abierto cómo aprovisionarlos. Se retiraron las rutas de registro público, confirmación de registro y acceso externo.
- Identity bloquea la cuenta durante 15 minutos después de cinco intentos fallidos. La pantalla usa el mismo mensaje para credenciales incorrectas, cuentas desconocidas o cuentas bloqueadas. Razor Pages valida los tokens antifalsificación de los formularios de entrada y salida.
- La persona responsable aprobó un máximo de siete días desde el inicio de sesión, sin extensión automática por actividad. Este es el límite adoptado para la sesión que el ejercicio describe hasta cerrar sesión. El formulario informa de la vigencia. La cookie de Identity usa `Secure`, `HttpOnly`, `SameSite=Lax` y el prefijo `__Host-`. [Cookies de autenticación de ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0)
- Data Protection usa el nombre de aplicación estable `HncContacts` y el almacén del perfil del sistema. En Windows con perfil disponible, las claves se guardan en `%LOCALAPPDATA%\ASP.NET\DataProtection-Keys` y quedan cifradas con DPAPI. Para que la sesión sobreviva a un reinicio, conserva las claves y su acceso bajo la misma cuenta del sistema, el mismo nombre de aplicación, la misma base y el mismo host HTTPS. Un despliegue sin perfil persistente necesita un almacén de claves persistente accesible para su identidad de ejecución. [Almacenamiento predeterminado de claves de ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/default-settings?view=aspnetcore-10.0)
- El POST de cierre ordena al navegador eliminar su cookie. El servidor sigue aceptando una copia válida de esa cookie mientras cumpla las verificaciones de Identity y esté dentro de su vigencia. El cierre carece de revocación individual de tickets en servidor.

## Verificación del incremento

Codex compiló el proyecto con `dotnet build HncContacts.csproj --no-restore` (0 advertencias y 0 errores), restauró la herramienta EF y aplicó las migraciones sobre una SQLite temporal. Aprovisionó la cuenta sintética enviando la contraseña por entrada estándar desde el proceso de prueba. Ejecutó el flujo en Chromium con Playwright y un perfil temporal.

| Caso | Recorrido reproducible | Resultado observado |
| --- | --- | --- |
| Acceso anónimo | Visitar `/`, `/Privacy` y `/Identity/Account/Manage` con un perfil nuevo. | HTTP 302 al acceso. |
| Registro público | Consultar y enviar un POST a `/Identity/Account/Register`, `RegisterConfirmation` y `ExternalLogin` bajo la misma ruta de Identity. | HTTP 404 en GET y HTTP 405 en POST. El formulario de acceso carece de enlace de registro. |
| Alta autorizada | Ejecutar el comando con confirmación distinta, luego con confirmación válida y repetir el alta válida. | Se rechazaron la confirmación distinta y el duplicado. La base temporal quedó con una cuenta confirmada y con hash de contraseña. |
| Credenciales y bloqueo | Enviar un correo desconocido y una contraseña incorrecta. Tras una entrada válida que reinicia el contador, realizar cinco fallos para la misma cuenta y volver a intentar con la contraseña correcta. | Mensaje genérico en los rechazos. El bloqueo persistió en SQLite y rechazó la contraseña correcta. |
| Sesión persistente | Iniciar sesión desde la redirección de `/Privacy`, recargar y comprobar el vencimiento en las herramientas del navegador. Cerrar por completo Chromium, reiniciar la aplicación y reabrir el mismo perfil. Para verificar el regreso al día siguiente, repetir la reapertura al día siguiente con ese perfil y sin cerrar sesión. | Volvió a `/Privacy` al iniciar sesión. La cookie registró siete días de vigencia. Tras reabrir Chromium y reiniciar la aplicación, `/Privacy` siguió accesible y la fecha de expiración se conservó. Transcurrieron segundos entre ambos arranques. |
| Antifalsificación y cierre | Enviar POST sin token al acceso y a la salida. Consultar la salida vía GET y luego usar el botón de salida. Volver a la página privada. | Ambos POST sin token devolvieron 400. El GET conservó la sesión. El botón eliminó la cookie y la página privada volvió a redirigir al acceso. Una copia sintética previa, conservada en memoria durante la prueba, todavía obtuvo HTTP 200. |

Quedan pendientes la revisión de la persona responsable y la comprobación con un día real transcurrido. En el siguiente sprint, conviene repetir el acceso anónimo cuando se incorporen las páginas del directorio.

## Prompt

```text
Ejecuta solo el Sprint 3. Implementa acceso privado con Identity y una forma
reproducible de crear una cuenta de prueba. Implementa y documenta la sesión
persistente, sus límites y el cierre. Verifica acceso anónimo, contraseña
incorrecta, reapertura del navegador, cierre y antifalsificación. Registra los
resultados observados y aplica la Definición de Terminado.
```
