# Vonex · Gestor de contactos para HNC

Aplicación web interna para administrar clientes y proveedores con autenticación, validación de datos, fotografías privadas y una bitácora de cambios.

El núcleo de los sprints 1–7 tiene verificación técnica registrada. La evolución FE-01 a FE-08 incorporó el acceso rediseñado, la demo aislada, la navegación, los filtros y la paginación, mejoras en formularios, ficha y bitácora, ajustes de accesibilidad y rendimiento, y una guía de demostración. La revisión personal de la entrega sigue pendiente de documentar.

## Requisitos del ejercicio

| Mínimo de HNC | Implementación y evidencia |
| --- | --- |
| 1. Gestionar contactos | El [directorio](Pages/Contacts) permite crear, ver, buscar, editar y eliminar fichas con nombres, apellidos, DNI, uno o más teléfonos, uno o más correos y foto. La búsqueda cubre nombres y apellidos, DNI, teléfono y correo. Hay cobertura en las [pruebas de servidor](tests/HncContacts.Tests/ContactPageTests.cs) y el [recorrido de navegador](tests/HncContacts.Tests/browser_check.py). |
| 2. Aplicar reglas en el servidor | [Validación de fichas](Pages/Contacts/ContactInput.cs), [validación de fotos](Pages/Contacts/PhotoUpload.cs) e [índice único de DNI](Data/ApplicationDbContext.cs). Los motivos y límites se explican en [Reglas de negocio](#reglas-de-negocio). |
| 3. Dar acceso solo a cuentas registradas y conservar la sesión | [Aprovisionamiento local](Access/UserProvisioning.cs), [inicio de sesión](Areas/Identity/Pages/Account/Login.cshtml.cs) y [cookie persistente](Program.cs). Se verificó la reapertura del navegador y el cierre; la caducidad y el alcance de las pruebas se explican en [Acceso, cookies y claves](#acceso-cookies-y-claves). |
| 4. Proteger contraseñas, subidas, páginas, datos y claves | Identity guarda hashes de contraseñas. [La aplicación](Program.cs) exige autenticación en el directorio y la bitácora y protege los POST con antifalsificación. Las [fotos](Pages/Contacts/Photo.cshtml.cs) se sirven por una ruta autenticada. La configuración local versionada carece de secretos. |
| 5. Usar un monolito con base relacional | Un [proyecto web](HncContacts.csproj) con Razor Pages, Identity, EF Core y SQLite. Las [migraciones](Data/Migrations) crean el esquema desde una base vacía. |
| 6. Trabajar con agentes y Git | [AGENTS.md](AGENTS.md) y el [plan de sprints](sprints-hnc/00-plan-scrum.md) conservan las instrucciones y los criterios. El historial muestra incrementos con mensajes descriptivos. La [matriz técnica](sprints-hnc/07-entrega.md#matriz-de-requisitos) registra las comprobaciones de los agentes. |

Los seis mínimos se cotejaron con el enunciado Word de HNC. El [resumen operativo](sprints-hnc/00-contexto.md) está versionado. La revisión y sustentación personal forman parte del ejercicio.

## Instalación local

El procedimiento se verificó en Windows con PowerShell, [.NET SDK 10.0.405](https://dotnet.microsoft.com/download/dotnet/10.0) y `dotnet-ef` 10.0.16, fijado en [el manifiesto de herramientas](dotnet-tools.json). SQLite se usa a través de NuGet y funciona sin un servidor de base de datos separado. Abre la raíz del proyecto, obtenida al clonar el repositorio o extraer el ZIP, y ejecuta:

```powershell
dotnet --list-sdks
dotnet dev-certs https --trust
dotnet restore
dotnet tool restore
dotnet tool run dotnet-ef -- database update
dotnet run --project HncContacts.csproj --no-launch-profile -- provision-user prueba@example.test
dotnet run --project HncContacts.csproj --launch-profile https
```

La migración crea `app.db` en la raíz. El comando `provision-user` crea la primera cuenta confirmada y solicita dos veces una contraseña de forma interactiva, sin mostrarla al escribir. Usa el correo sintético del ejemplo y una contraseña nueva que cumpla la política de Identity. El registro público está deshabilitado.

Abre [https://localhost:7167/](https://localhost:7167/) e inicia sesión con la cuenta que aprovisionaste. El [perfil HTTPS](Properties/launchSettings.json) también escucha en `http://localhost:5292/` y redirige a HTTPS. [appsettings.json](appsettings.json) sirve como ejemplo de configuración sin secretos y apunta a la base local excluida de Git. La aplicación obtiene sus ajustes de ASP.NET Core y funciona sin un archivo `.env`.

## Demostración local

La demostración usa una base independiente en `%LOCALAPPDATA%\HncContacts\Demo\hnc-demo.db`; no lee ni modifica la base normal `app.db`. Ejecuta la carga de forma explícita, aprovisiona una cuenta ficticia mediante el flujo existente e inicia el modo demo:

```powershell
dotnet run --project HncContacts.csproj --no-launch-profile -- seed-demo
dotnet run --project HncContacts.csproj --no-launch-profile -- demo provision-user demo@example.test
dotnet run --project HncContacts.csproj --no-launch-profile -- demo
```

La aplicación de demo abre `https://localhost:7267/`. `seed-demo` aplica las migraciones y carga 20 fichas sintéticas de las tres categorías solo si la tabla de contactos está vacía; incluye medios adicionales, una coincidencia deliberada de teléfono y correo entre dos fichas, y gráficos generados en PNG y JPEG. Volver a ejecutar la carga no duplica ni reemplaza fichas existentes. La cuenta no se crea con la carga: aprovisiónala con una contraseña local cuando se solicite y no la guardes en el repositorio. Para recorrer la interfaz, busca `Taller Horizonte` y `Estudio Brújula`: ambas fichas muestran el aviso de medios compartidos y tienen imágenes PNG y JPEG, respectivamente.

Para pruebas aisladas, define `HNC_DEMO_ROOT` con una ruta absoluta fuera del repositorio antes de ejecutar cualquiera de los tres comandos; los comandos de carga, aprovisionamiento y arranque usan esa misma raíz. El modo demo mantiene su base y cookie separadas del modo normal.

### Recorrido de la demo

1. Inicia sesión con la cuenta sintética que aprovisionaste. En el directorio, combina la búsqueda con el filtro de tipo y usa **Limpiar filtros** para volver a todas las fichas.
2. Abre **Taller Horizonte** y **Estudio Brújula** para revisar la fotografía, los datos propios y el aviso de medios compartidos.
3. Crea una ficha ficticia con foto y varios medios. Edítala, reemplaza la foto y elimina la ficha. Consulta las tres acciones en **Bitácora** y comprueba que la baja conserva la referencia de la ficha.

[Directorio de la demo a 1365 × 900](sprints-hnc/evidencia-frontend/directorio-escritorio.png) · [Directorio de la demo a 360 × 800](sprints-hnc/evidencia-frontend/directorio-movil.png)

## Arquitectura y modelo de datos

Razor Pages reúne pantallas y manejadores en un proyecto ASP.NET Core 10. Identity y EF Core 10.0.16 reutilizan la infraestructura de cuentas y migraciones. SQLite facilita reproducir la prueba con un archivo local y permite aplicar restricciones relacionales. Una ficha se relaciona con varios teléfonos y correos y una sola foto. Las cuentas de Identity se relacionan con sus eventos de auditoría y el evento conserva el identificador de la ficha aun después de una baja. Consulta el [diagrama del Sprint 2](sprints-hnc/02-arquitectura.md#der-conceptual-para-validar) y el [esquema de la aplicación](Data/ApplicationDbContext.cs).

## Reglas de negocio

- **DNI y nombres.** Los nombres y apellidos son obligatorios, con hasta 100 caracteres cada uno. El DNI tiene ocho dígitos ASCII y se guarda como texto para conservar ceros iniciales. El índice único de SQLite impide crear dos fichas con el mismo DNI incluso si se guardan simultáneamente.
- **Teléfonos y correos.** Se exige al menos uno de cada tipo para que ambas vías de contacto estén disponibles. El alcance se limita a móviles peruanos de nueve dígitos, iniciados en 9 y con prefijo `+51` opcional. Se normalizan a E.164. El correo se valida por formato y se normaliza a minúsculas para buscar y comparar. Se rechazan los duplicados dentro de una misma ficha y se permiten medios compartidos entre fichas, como un correo de oficina.
- **Fotografía.** El alta requiere JPEG o PNG de hasta 5 MiB y 2048 × 2048 píxeles. El límite acota el uso de memoria y almacenamiento. El servidor comprueba el contenido, decodifica la imagen y la vuelve a codificar antes de guardar el BLOB en SQLite. La edición permite conservar la foto o reemplazarla.

## Mejoras del proyecto

- **Clasificación y paginación.** Los filtros se combinan con la búsqueda, se conservan al cambiar de página y muestran 20 fichas por página. Una ficha «Ambos» aparece en los filtros de clientes y proveedores. [Consulta del directorio](Pages/Contacts/Index.cshtml.cs).
- **Aviso de coincidencias y bitácora.** El aviso de un medio compartido es genérico. Cada alta, cambio o baja se guarda en la misma transacción que su evento, que contiene el identificador del operador, la acción, la hora UTC y la referencia de ficha. La bitácora conserva las bajas sin copiar los datos de contacto y pagina 50 eventos por vista. [Consulta de bitácora](Pages/Audit/Index.cshtml.cs) y [verificación del Sprint 6](sprints-hnc/06-calidad-datos.md).
- **Fotos privadas y demo aislada.** Servir las imágenes por una ruta autorizada protege los datos de las fichas. La [demo sintética](#demostración-local) permite recorrer los flujos con datos y cuenta separados.
- **Accesibilidad y rendimiento.** La interfaz incorpora navegación por teclado, salto al contenido, foco visible, un listado adaptable y estilos para movimiento reducido. Se verificaron recorridos a 360 px y se redujeron las descargas del directorio. [Evidencia de interfaz](#verificación-de-la-versión-de-interfaz).

La versión mantiene correo y contraseña con aprovisionamiento local. Google queda como opción si el equipo necesita utilizar cuentas gestionadas de Google Workspace.

## Acceso, cookies y claves

Las páginas del directorio, fotos y bitácora requieren autenticación. Identity almacena hashes de contraseñas y bloquea nuevos intentos durante 15 minutos después de cinco fallos. Razor Pages valida tokens antifalsificación en las operaciones POST. Las fotos se sirven con `Cache-Control: no-store` y `X-Content-Type-Options: nosniff`.

La cookie `__Host-HncContacts` usa `Secure`, `HttpOnly` y `SameSite=Lax`. El navegador la conserva al recargar y al volver a abrir su perfil, incluso al día siguiente mientras siga vigente y las claves de Data Protection permitan validarla. Vence a los siete días sin extenderse al navegar. Cerrar sesión retira la cookie de ese navegador. Una copia que siga siendo válida puede utilizarse hasta que caduque o deje de validarse, porque la aplicación carece de una lista de revocación en el servidor.

La aplicación fija el nombre de Data Protection como `HncContacts` y utiliza el almacén predeterminado de ASP.NET Core. En Windows, cuando el perfil del usuario está disponible, las claves se guardan en `%LOCALAPPDATA%\ASP.NET\DataProtection-Keys` y se protegen en reposo con DPAPI. Las claves tienen 90 días de vigencia por defecto; conserva las claves anteriores para poder descifrar cookies existentes. En otro entorno revisa la ubicación predeterminada del host y configura almacenamiento persistente, protección en reposo y, si hay varias instancias, un anillo de claves compartido. Consulta [Microsoft Learn: configuración predeterminada de Data Protection](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/default-settings?view=aspnetcore-10.0).

Las cuentas autenticadas comparten el mismo acceso al directorio y la bitácora. Para un despliegue real, el sistema operativo debe restringir el acceso a la base SQLite y a sus copias, que contienen datos personales.

## Limitaciones conocidas

- La prueba de sesión registró reapertura del navegador y reinicio de la aplicación en segundos. La espera real de 24 horas y la caducidad al cabo de siete días siguen sin medirse. La caducidad fija a siete días deja un cumplimiento parcial del enunciado, que pide conservar la sesión hasta que la persona la cierre.
- `/Identity/Account/Manage/Disable2fa` puede devolver HTTP 500 si una cuenta autenticada abre directamente esa ruta con 2FA desactivada. La página de gestión muestra el botón solo cuando 2FA está activa. El fallo afecta esa página de administración en el estado indicado. El GET carece de escrituras y el acceso normal con contraseña y el directorio usan flujos independientes. [Código de Identity UI 10.0.16](https://github.com/dotnet/aspnetcore/blob/v10.0.16/src/Identity/UI/src/Areas/Identity/Pages/V5/Account/Manage/Disable2fa.cshtml.cs#L45-L58).
- La página «Privacidad» conserva el texto de plantilla. Los controles de acceso y de archivos descritos arriba sí están implementados.

## Verificación

Pruebas automatizadas:

```powershell
dotnet test tests\HncContacts.Tests\HncContacts.Tests.csproj
```

Para las pruebas de navegador, instala Playwright y Chromium en un entorno con Python:

```powershell
python -m pip install --user playwright
python -m playwright install chromium
```

La prueba de la demo crea datos y una cuenta sintéticos en una carpeta temporal, verifica que una base normal de control quede intacta y recorre el directorio y las fotos. Requiere el puerto 7267 libre:

```powershell
dotnet build HncContacts.csproj
python tests\HncContacts.Tests\demo_check.py
```

Para probar el acceso y el directorio normal, usa dos terminales de PowerShell, una base temporal y un puerto distinto al de la instancia de uso diario. Con el puerto 7367 libre, ejecuta en la primera terminal:

```powershell
$testDir = Join-Path $env:TEMP ("hnc-browser-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $testDir | Out-Null
$env:ConnectionStrings__DefaultConnection = "Data Source=$(Join-Path $testDir 'app.db');Cache=Shared"
$env:HNC_TEST_EMAIL = "e2e@example.test"
dotnet tool run dotnet-ef -- database update
dotnet run --project HncContacts.csproj --no-launch-profile -- provision-user $env:HNC_TEST_EMAIL
dotnet run --project HncContacts.csproj --no-launch-profile -- --environment Development --urls https://localhost:7367
```

Escribe la contraseña sintética cuando el aprovisionador la solicite; después deja esta terminal ejecutando el servidor. En la segunda, usa el mismo correo y contraseña:

```powershell
$env:HNC_TEST_BASE_URL = "https://localhost:7367"
$env:HNC_TEST_EMAIL = "e2e@example.test"
$secure = Read-Host "Contraseña temporal de prueba" -AsSecureString
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try {
    $env:HNC_TEST_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    python tests\HncContacts.Tests\login_check.py
    python tests\HncContacts.Tests\browser_check.py
}
finally {
    Remove-Item Env:\HNC_TEST_BASE_URL, Env:\HNC_TEST_EMAIL, Env:\HNC_TEST_PASSWORD -ErrorAction SilentlyContinue
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    $secure.Dispose()
}
```

Al terminar, detén el servidor con `Ctrl+C` en la primera terminal y ejecuta:

```powershell
Remove-Item Env:\ConnectionStrings__DefaultConnection, Env:\HNC_TEST_EMAIL -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $testDir -Recurse -Force
```

El segundo comando elimina la carpeta temporal `$testDir` que creó el procedimiento. Usa estos recorridos únicamente con la base aislada y la cuenta sintética.

La reproducción limpia de `89ebdfc` con SDK 10.0.405 restauró dependencias y herramientas, compiló con 0 advertencias y errores, aplicó migraciones a SQLite nueva y pasó 21 pruebas. En Chromium se verificaron reapertura y reinicio con cookie vigente, bloqueo tras cinco fallos, antifalsificación, cierre y el comportamiento de una copia de la cookie. También pasó la prueba HTTP con 51 eventos. [Registro del Sprint 7](sprints-hnc/07-entrega.md#registro-de-verificación).

### Verificación de la versión de interfaz

Una extracción limpia de `18551ff` con .NET SDK 10.0.405 restauró las dependencias y `dotnet-ef`, compiló sin advertencias ni errores, aplicó las migraciones a una SQLite nueva y pasó las 22 pruebas .NET. `demo_check.py` aprovisionó una cuenta sintética, verificó las 20 fichas en la base aislada y comprobó que volver a ejecutar la carga conserva los registros y la base normal.

En Chromium, `login_check.py` y `browser_check.py` verificaron el salto al contenido, el menú a 360 px con una cuenta larga y el recorrido de formularios, ficha y bitácora. La bitácora paginó 51 eventos y conservó la referencia de la ficha eliminada. Las páginas de gestión de cuenta probadas cargaron jQuery y sus validadores sin errores. La revisión de `d1e36d7` comprobó los ajustes de alineación del filtro en escritorio y el mensaje visible al consultar una categoría inválida.

En el Directorio a 360 px, con caché desactivada, Chromium pasó de seis recursos CSS y JavaScript y 428 076 bytes transferidos en `2004f13` a cuatro recursos y 339 789 bytes en `18551ff`. El Directorio dejó de descargar jQuery y el script vacío `site.js`; el área de Identity sigue cargando jQuery para su validación.

## Uso de agentes y revisión

Codex implementó el backend y las pruebas; GitHub Copilot definió criterios, revisó privacidad y seguridad, trabajó las vistas y verificó los flujos de navegador. En Sprint 6, Copilot detectó que una primera versión materializaba los teléfonos y correos compartidos aunque la vista solo necesitaba saber si había coincidencia. Se cambió a consultas de existencia sobre valores normalizados y un booleano, evitando exponer esos medios en el modelo de la vista.

La revisión técnica corresponde a los agentes citados. Para cerrar el ejercicio, la persona responsable debe revisar el código, probar los recorridos que sustentará, dejar registro de sus propias decisiones y explicar el código generado con sus palabras.

## Entrega

HNC solicita el enlace al [repositorio público de GitHub](https://github.com/cerex145/proyecto-vonex) y un ZIP de hasta 100 MB en el formulario del correo de convocatoria. La guía de postulación indica usar el mismo correo durante el proceso.

Los ZIP preparados en los sprints iniciales corresponden a versiones anteriores a la evolución frontend. Queda pendiente generar el ZIP desde el commit público que se entregue y verificar que el enlace apunte a la misma versión. Excluye dependencias instaladas, archivos de secretos como `.env`, bases locales, fotos subidas, claves y resultados de compilación. Comprueba el tamaño y el contenido. La revisión personal y el envío del formulario siguen sin constar. [Criterios de entrega](sprints-hnc/07-entrega.md#aceptación).

## Mejoras futuras

- Definir una política de retención y respaldo para la bitácora y la base SQLite.
- Completar la página de privacidad y resolver el error de gestión de 2FA.
- Agregar roles si se requiere limitar quién puede consultar o modificar fichas.
- Para despliegues con varias instancias, configurar un anillo de claves de Data Protection compartido y evaluar una base relacional como PostgreSQL.

## Skills para agentes

Las skills compartidas de Codex y GitHub Copilot están en `.agents/skills`. Consulta `AGENTS.md` para saber cuándo aplicarlas. Para actualizar las skills ya instaladas:

```powershell
npx skills update --project --yes
```

## Colaboración

Copilot y Codex trabajan en el mismo repositorio y árbol compartido, por turnos y según el reparto de cada sprint. Consulta [AGENTS.md](AGENTS.md) y el [índice de sprints](sprints-hnc/README.md) antes de modificar archivos. La aceptación y el envío corresponden a la persona responsable.
