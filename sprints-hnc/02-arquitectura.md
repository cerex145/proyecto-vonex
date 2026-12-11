# Sprint 2 | Arquitectura y modelo relacional

**Objetivo.** Elegir un stack que la persona responsable pueda sustentar y arrancar el monolito con una base vacía.

**Backlog.** P02. Requisitos R2, R4 y R5.

## Tareas

1. Validar ASP.NET Core 10, Razor Pages, EF Core, Identity y SQLite. Justificar por qué encajan con C#, una sola aplicación y una instalación reproducible. Explicar cuándo otra base relacional tendría sentido.
2. Preparar el diagrama entidad-relación en Mermaid. Incluir usuarios, contacto, teléfono, correo y fotografía. Incorporar sesión y eventos si se decide persistirlos.
3. Documentar cardinalidades, claves e índices. El contacto tiene uno o más teléfonos, uno o más correos y una foto. El DNI es globalmente único. La bitácora debe conservar eventos aunque se elimine una ficha.
4. Definir reglas de DNI, normalización de teléfonos y correos, categorías y límites de imágenes. Justificar qué valida el formulario, el servidor y la base.
5. Crear el esqueleto del monolito y la migración inicial. Probar la migración sobre una SQLite limpia.

## DER conceptual para validar

La ficha tiene un identificador interno y un DNI único. Las claves foráneas de los medios y la foto apuntan a la ficha. El evento de auditoría conserva el identificador de la ficha después de la baja. En el Sprint 2 se confirma si la foto tendrá su propia tabla o un campo en el contacto y si hace falta una entidad de sesión para revocación en servidor.

Una cookie persistente de Identity no requiere por sí sola una tabla `SESION`. Añádela únicamente si se necesita inventario o revocación de sesiones en servidor; si se elige autenticación por cookie, documenta por separado la duración de la cookie y la persistencia de las claves de Data Protection.

```mermaid
erDiagram
    CONTACTO ||--|{ TELEFONO : tiene
    CONTACTO ||--|{ CORREO : tiene
    CONTACTO ||--|| FOTO : tiene
    USUARIO ||--o{ SESION : abre
    USUARIO ||--o{ EVENTO_AUDITORIA : realiza
    CONTACTO {
        int id PK
        string dni UK
        string nombres
        string apellidos
        string categoria
    }
    TELEFONO {
        int id PK
        int contacto_id FK
        string numero_normalizado
    }
    CORREO {
        int id PK
        int contacto_id FK
        string direccion_normalizada
    }
    FOTO {
        int contacto_id PK,FK
        bytes contenido
    }
    USUARIO {
        string id PK
    }
    SESION {
        string id PK
        string usuario_id FK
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

- [ ] Quedan documentadas las versiones propuestas, cómo instalarlas y los motivos de la elección.
- [ ] El DER tiene cardinalidades y claves legibles. Identifica las entidades que aún son proyección.
- [ ] La migración crea las tablas de este incremento y el índice único de DNI.
- [ ] El proyecto compila y se puede inspeccionar el esquema desde una base recién creada.

**Evidencia esperada.** DER, decisión de stack y salidas de compilación y migración.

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
