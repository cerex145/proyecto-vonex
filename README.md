# HNC | Gestor de contactos

Monolito web en ASP.NET Core Razor Pages para gestionar contactos internos. Identity, SQLite, el modelo relacional y el directorio CRUD del Sprint 4 están implementados; el incremento espera revisión humana.

## Requisitos

- .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0

## Ejecutar localmente

Desde la raíz del repositorio:

```text
dotnet restore
dotnet tool restore
dotnet tool run dotnet-ef -- database update
dotnet run --project HncContacts.csproj
```

La base de desarrollo `app.db` se crea localmente y está excluida de Git. No guardar datos personales reales ni credenciales en el repositorio.

## Estado y decisiones

- Un único proyecto web Razor Pages, EF Core 10, ASP.NET Core Identity y SQLite.
- DNI almacenado como texto, índice único y restricción de ocho dígitos.
- Contactos, teléfonos, correos, fotos y eventos de auditoría tienen tablas relacionales.
- El plan, criterios y decisiones por sprint están en [`sprints-hnc`](sprints-hnc/README.md).
- El Word original del ejercicio no está versionado; el resumen de `sprints-hnc/00-contexto.md` se usa provisionalmente.

## Skills para agentes

Las skills compartidas de Codex y GitHub Copilot están en `.agents/skills`. Consulta `AGENTS.md` para saber cuándo aplicarlas. Para actualizar las skills ya instaladas:

```text
npx skills update --project --yes
```

## Colaboración

Copilot y Codex trabajan en este mismo repositorio y árbol compartido, por turnos y según el reparto de cada sprint. Sprints 1 y 2 están cerrados; Sprint 3 está implementado y pendiente de revisión humana y verificación real a 24 horas; Sprint 4 está implementado y probado técnicamente, pendiente de revisión humana. Lee `AGENTS.md` y el documento del sprint antes de modificar archivos. la persona responsable aprueba las decisiones, revisa personalmente y autoriza cualquier publicación o envío.
