# Sprint 2 | Arquitectura y modelo relacional

**Objetivo.** Elegir un stack que la persona responsable pueda sustentar y arrancar el monolito con una base vacía.

**Backlog.** P02. Requisitos R2, R4 y R5.

## Reparto de trabajo

- **Copilot:** definió el modelo, las restricciones y la decisión de stack; implementó el scaffold y dejó evidencia de build/migración en el commit `5288412`.
- **Codex:** este sprint está cerrado; no recrear el scaffold ni las migraciones. Leer el esquema existente y usarlo como base para el Sprint 3.
- **la persona responsable:** aprobó la fuente resumida de forma provisional; la decisión final de alcance sigue suya.

## Tareas

1. Validar ASP.NET Core 10, Razor Pages, EF Core, Identity y SQLite. Justificar por qué encajan con C#, una sola aplicación y una instalación reproducible. Explicar cuándo otra base relacional tendría sentido.
2. Preparar el diagrama entidad-relación en Mermaid. Incluir usuarios, contacto, teléfono, correo, fotografía y auditoría. No modelar sesiones como entidades salvo que se requiera revocación en servidor.
3. Documentar cardinalidades, claves e índices. El contacto tiene uno o más teléfonos, uno o más correos y una foto. El DNI es globalmente único. La bitácora debe conservar eventos aunque se elimine una ficha.
4. Definir reglas de DNI, normalización de teléfonos y correos, categorías y límites de imágenes. Justificar qué valida el formulario, el servidor y la base.
5. Crear el esqueleto del monolito y la migración inicial. Probar la migración sobre una SQLite limpia.

## DER conceptual para validar

La ficha tiene un identificador interno y un DNI único. Las claves foráneas de los medios y la foto apuntan a la ficha. El evento de auditoría conserva el identificador de la ficha después de la baja. La fotografía se modela en una tabla uno a uno. La tabla de sesión queda fuera del modelo porque Identity usa una cookie; solo se añadirá si se decide revocarla por sesión desde el servidor.

## Decisiones para el incremento

- **Stack:** SDK .NET 10.0.405, ASP.NET Core Razor Pages y paquetes EF Core/Identity/SQLite 10.0.16. Se mantiene una sola aplicación web; no se añade una API separada.
- **Contacto:** DNI como texto para conservar ceros iniciales, con índice único y restricción de ocho dígitos en SQLite. Categoría como enum `Cliente`, `Proveedor` o `Ambos`.
- **Medios:** teléfono y correo conservan el valor mostrado y uno normalizado para búsqueda/comparación. El correo se recorta y se normaliza en minúsculas; el teléfono se normalizará a E.164 tras validar el prefijo peruano. La pareja contacto/valor normalizado es única dentro de la ficha, pero puede compartirse entre fichas. El servidor valida formatos y exige al menos un medio de cada tipo.
- **Fotografía:** relación uno a cero-o-uno con contenido binario y tipo de contenido en SQLite; no se sirve desde `wwwroot`. El alta exigirá la foto desde el Sprint 5. Se fija un máximo inicial de 5 MiB y 2048 × 2048 píxeles, sujeto a verificación con el enunciado original.
- **Auditoría:** guarda usuario, acción, hora UTC y un identificador de contacto sin clave foránea a la ficha, para que sobreviva a su baja. La FK del usuario restringe borrar cuentas con eventos. Los valores personales no se duplican en el evento.
- **Sesión:** no hay tabla de sesión. Una cookie persistente no equivale a una sesión revocable en servidor; el Sprint 3 debe decidir expiración y persistencia de claves de Data Protection.

Razor Pages, EF Core e Identity mantienen UI, lógica y persistencia dentro de un monolito que aprovecha la experiencia de la persona responsable con C#. SQLite facilita una base reproducible para esta prueba; si se necesitara concurrencia multiusuario o despliegue distribuido, se evaluaría PostgreSQL. El resumen del enunciado se usa como fuente provisional por decisión de la persona responsable; el original no se ha cotejado.

Para instalar y ejecutar: instala el SDK .NET 10 desde la página oficial y, desde la raíz, corre `dotnet restore`, `dotnet tool restore`, `dotnet tool run dotnet-ef -- database update` y `dotnet run --project HncContacts.csproj`.

```mermaid
erDiagram
    CONTACTO ||--|{ TELEFONO : tiene
    CONTACTO ||--|{ CORREO : tiene
    CONTACTO ||--o| FOTO : tiene
    USUARIO ||--o{ EVENTO_AUDITORIA : realiza
    CONTACTO {
        int id PK
        string dni UK
        string nombres
        string apellidos
        int categoria
    }
    TELEFONO {
        int id PK
        int contacto_id FK
        string numero
        string numero_normalizado
    }
    CORREO {
        int id PK
        int contacto_id FK
        string direccion
        string direccion_normalizada
    }
    FOTO {
        int contacto_id PK,FK
        string tipo_contenido
        bytes contenido
    }
    USUARIO {
        string id PK
    }
    EVENTO_AUDITORIA {
        int id PK
        string usuario_id FK
        int contacto_id_referencia
        string accion
        datetime fecha_utc
    }
```

## Aceptación

- [x] Quedan documentadas las versiones propuestas, cómo instalarlas y los motivos de la elección.
- [x] El DER tiene cardinalidades y claves legibles. Identifica las entidades que aún son proyección.
- [x] La migración crea las tablas de este incremento y el índice único de DNI.
- [x] El proyecto compila y se puede inspeccionar el esquema desde una base recién creada.

**Evidencia observada.** `dotnet build HncContacts.csproj --no-restore` terminó con 0 advertencias y 0 errores. `dotnet tool restore` restauró `dotnet-ef` 10.0.16. La migración `AddContactDirectorySchema` se aplicó a una SQLite temporal limpia; se comprobaron las tablas Identity/contactos/medios/foto/auditoría, el índice único y el rechazo de DNI duplicado o con formato inválido. La auditoría no tiene FK al contacto. Un GET local de la aplicación respondió HTTP 200. No se verificó contra el Word original.

**Commit sugerido.** `feat(sprint-2): preparar monolito y modelo relacional`

## Prompt

```text
Ejecuta solo el Sprint 2. Evalúa el stack propuesto respecto a mi experiencia
con C# y al monolito de HNC. Registra la decisión. Dibuja el DER con Mermaid y
explica restricciones, relaciones y reglas que la aplicación debe garantizar.
Prepara el esqueleto y una migración que se pueda ejecutar desde una base limpia.
Verifica la compilación y compara el esquema con el diagrama. Cierra con la
evidencia, decisiones y commit del sprint.
```
