# HNC | Gestor de contactos

Aplicación web interna para administrar clientes y proveedores con autenticación, validación de datos, fotografías privadas y una bitácora de cambios.

**Estado:** Sprints 1–7 tienen verificación técnica registrada. El ZIP final se generará desde el commit publicado de Sprint 7; la revisión humana y el envío siguen pendientes.

## Requisitos

- .NET 10 SDK. La verificación del proyecto usa SDK 10.0.405; comprueba la instalación con `dotnet --list-sdks`.
- En Windows, confía una vez el certificado HTTPS de desarrollo con `dotnet dev-certs https --trust`.

Instala el SDK desde [dotnet.microsoft.com/download/dotnet/10.0](https://dotnet.microsoft.com/download/dotnet/10.0).

## Ejecutar localmente

Desde PowerShell, en la raíz del repositorio:

```powershell
dotnet restore
dotnet tool restore
dotnet tool run dotnet-ef -- database update
dotnet run --project HncContacts.csproj -- provision-user prueba@example.test
dotnet run --project HncContacts.csproj --launch-profile https
```

La aplicación usa el perfil `https`: abre `https://localhost:7167/`. Mientras se ejecuta, `http://localhost:5292/` redirige a HTTPS. La base local `app.db` se crea al aplicar la migración y está excluida de Git.

El registro público de cuentas no está habilitado. Ejecuta `provision-user` una vez antes de iniciar la aplicación y escribe una contraseña dos veces cuando el comando la solicite. Usa una cuenta y datos sintéticos; no guardes contraseñas ni datos reales en el repositorio.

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

### Acceso de la versión

La versión usa correo y contraseña con cuentas aprovisionadas por el equipo. La decisión sobre Google se revisará si surge la necesidad de iniciar sesión con cuentas gestionadas de Google Workspace.

## Arquitectura y reglas de datos

- Monolito en un proyecto ASP.NET Core 10 Razor Pages, con EF Core/Identity 10.0.16 y SQLite.
- DNI tratado como texto, de ocho dígitos ASCII y globalmente único; se conserva cualquier cero inicial.
- Cada ficha requiere al menos un teléfono móvil peruano y un correo válido. Se aceptan teléfonos de nueve dígitos que empiezan en 9, con o sin `+51`, y se normalizan a E.164. Los correos se recortan y normalizan a minúsculas.
- Las categorías son cliente, proveedor o ambos. Un teléfono o correo normalizado puede compartirse entre fichas; el detalle muestra un aviso genérico sin identificar la otra ficha ni sus datos. Los medios duplicados dentro de una misma ficha se rechazan.
- El alta requiere una foto JPEG o PNG de hasta 5 MiB y 2048 × 2048 píxeles. El servidor valida y reencodifica la imagen; al editar puede conservarse o reemplazarse. El contenido se guarda como BLOB en SQLite, fuera de `wwwroot`.
- La bitácora conserva operador, acción, hora UTC y referencia de ficha, incluso tras eliminarla. No copia DNI, nombres, teléfonos, correos ni fotos al evento.

El diagrama, criterios y decisiones de cada sprint están en [`sprints-hnc`](sprints-hnc/README.md). El resumen del enunciado original está en [`sprints-hnc/00-contexto.md`](sprints-hnc/00-contexto.md); el Word de HNC no está versionado y debe cotejarse antes de la entrega final.

## Acceso, cookies y claves

Las páginas del directorio, fotos y bitácora requieren autenticación. La cookie de Identity se llama `__Host-HncContacts`, usa `Secure`, `HttpOnly` y `SameSite=Lax`, persiste siete días y no extiende ese plazo al navegar. Identity bloquea nuevos intentos durante 15 minutos después de cinco contraseñas incorrectas. Cerrar sesión retira la cookie del navegador, pero la aplicación no mantiene una lista de revocación en servidor: una copia válida de la cookie podría seguir utilizándose hasta que venza o deje de poder validarse. Las cuentas confirmadas se crean mediante el comando de aprovisionamiento local.

La aplicación fija el nombre de Data Protection como `HncContacts` y utiliza el almacén predeterminado de ASP.NET Core. En Windows, cuando el perfil del usuario está disponible, las claves se guardan en `%LOCALAPPDATA%\ASP.NET\DataProtection-Keys` y se protegen en reposo con DPAPI. Las claves tienen 90 días de vigencia por defecto; conserva las claves anteriores para poder descifrar cookies existentes. En otro entorno revisa la ubicación predeterminada del host y configura almacenamiento persistente, protección en reposo y, si hay varias instancias, un anillo de claves compartido. Consulta [Microsoft Learn: configuración predeterminada de Data Protection](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/default-settings?view=aspnetcore-10.0).

La foto se sirve únicamente desde una ruta autenticada, con `no-store` y protección contra MIME sniffing. Las credenciales y la base local no se incluyen en Git.

## Verificación

Pruebas automatizadas:

```powershell
dotnet test tests\HncContacts.Tests\HncContacts.Tests.csproj
```

La prueba de la demo crea datos y una cuenta sintéticos en una carpeta temporal, verifica que una base regular centinela no cambie y recorre el directorio y las fotos en Chromium. Requiere una compilación previa, Playwright/Chromium instalado y el puerto 7267 libre:

```powershell
dotnet build HncContacts.csproj
python tests\HncContacts.Tests\demo_check.py
```

El recorrido Chromium usa Python, Playwright y Chromium. Instala Playwright y el navegador de prueba una vez:

```powershell
python -m pip install --user playwright
python -m playwright install chromium
```

Usa dos terminales de PowerShell y una base aislada. En la primera:

```powershell
$testDir = Join-Path $env:TEMP ("hnc-browser-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $testDir | Out-Null
$env:ConnectionStrings__DefaultConnection = "Data Source=$(Join-Path $testDir 'app.db');Cache=Shared"
$env:HNC_TEST_EMAIL = "e2e@example.test"
dotnet tool run dotnet-ef -- database update
dotnet run --project HncContacts.csproj -- provision-user $env:HNC_TEST_EMAIL
dotnet run --project HncContacts.csproj --launch-profile https
```

Escribe la contraseña sintética cuando el aprovisionador la solicite; después deja esta terminal ejecutando el servidor. En la segunda, usa el mismo correo y contraseña:

```powershell
$env:HNC_TEST_EMAIL = "e2e@example.test"
$secure = Read-Host "Contraseña temporal de prueba" -AsSecureString
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try {
    $env:HNC_TEST_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    python tests\HncContacts.Tests\login_check.py
    python tests\HncContacts.Tests\browser_check.py
}
finally {
    Remove-Item Env:\HNC_TEST_EMAIL, Env:\HNC_TEST_PASSWORD -ErrorAction SilentlyContinue
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    $secure.Dispose()
}
```

Al terminar, detén el servidor con `Ctrl+C` en la primera terminal y ejecuta:

```powershell
Remove-Item Env:\ConnectionStrings__DefaultConnection, Env:\HNC_TEST_EMAIL -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $testDir -Recurse -Force
```

El segundo comando elimina solo la carpeta temporal `$testDir` creada en la primera terminal; no lo apuntes a otra ruta. El recorrido Chromium verifica los flujos funcionales. Una prueba separada de sesión en Sprint 7 reabrió Chromium y reinició la aplicación mientras la cookie seguía vigente. Duró segundos: no se esperaron 24 horas ni se midió el transcurso real de los siete días. No ejecutes estas pruebas contra la base de desarrollo ni uses credenciales reales.

La reproducción limpia del commit `89ebdfc0aada729dcf5e3c595f305294b9874142` usó .NET SDK 10.0.405: restauró dependencias y herramientas, compiló con 0 advertencias y errores, aplicó migraciones a SQLite nueva y pasó 21 pruebas. Chromium y la prueba HTTP con 51 eventos también pasaron. La sesión sobrevivió a reabrir el navegador y reiniciar la aplicación; se comprobaron bloqueo tras cinco fallos, antifalsificación, cierre de sesión y el límite de la cookie copiada descrito arriba. La prueba duró segundos, no 24 horas. Los resultados detallados y los pendientes humanos están en `sprints-hnc/07-entrega.md`.

### Verificación de la versión de interfaz

Una extracción limpia de `18551ff` con .NET SDK 10.0.405 restauró las dependencias y `dotnet-ef`, compiló sin advertencias ni errores, aplicó las migraciones a una SQLite nueva y pasó las 22 pruebas .NET. `demo_check.py` aprovisionó una cuenta sintética, verificó las 20 fichas en la base aislada y comprobó que volver a ejecutar la carga conserva los registros y la base normal.

En Chromium, `login_check.py` y `browser_check.py` verificaron el salto al contenido, el menú a 360 px con una cuenta larga y el recorrido de formularios, ficha y bitácora. La bitácora paginó 51 eventos y conservó la referencia de la ficha eliminada. Las páginas de gestión de cuenta probadas cargaron jQuery y sus validadores sin errores. En la revisión final, los controles del filtro quedaron alineados en escritorio y el mensaje siguió visible al consultar una categoría inválida.

En el Directorio a 360 px, con caché desactivada, Chromium pasó de seis recursos CSS y JavaScript y 428 076 bytes transferidos en `2004f13` a cuatro recursos y 339 789 bytes en `18551ff`. El Directorio dejó de descargar jQuery y el script vacío `site.js`; el área de Identity sigue cargando jQuery para su validación.

## Uso de agentes y revisión

Codex implementó el backend y las pruebas; GitHub Copilot definió criterios, revisó privacidad y seguridad, trabajó las vistas y verificó los flujos de navegador. En Sprint 6, Copilot detectó que una primera versión materializaba los teléfonos y correos compartidos aunque la vista solo necesitaba saber si había coincidencia. Se cambió a consultas de existencia sobre valores normalizados y un booleano, evitando exponer esos medios en el modelo de la vista.

La revisión técnica de agentes no sustituye la revisión personal que exige HNC. La persona responsable debe confirmar las decisiones, cotejar el enunciado Word, revisar el código y aprobar cualquier publicación o envío.

## Mejoras futuras

- Definir una política de retención y respaldo para la bitácora y la base SQLite.
- Agregar roles si se requiere limitar quién puede consultar o modificar fichas.
- Para despliegues con varias instancias, configurar un anillo de claves de Data Protection compartido y evaluar una base relacional como PostgreSQL.

## Skills para agentes

Las skills compartidas de Codex y GitHub Copilot están en `.agents/skills`. Consulta `AGENTS.md` para saber cuándo aplicarlas. Para actualizar las skills ya instaladas:

```powershell
npx skills update --project --yes
```

## Colaboración

Copilot y Codex trabajan en este mismo repositorio y árbol compartido, por turnos y según el reparto de cada sprint. Sprints 1–6 están implementados y verificados técnicamente; lee `AGENTS.md` y el documento del sprint antes de modificar archivos. La revisión personal, aceptación y envío de la entrega corresponden a la persona responsable.
