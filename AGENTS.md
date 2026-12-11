# Acuerdos de trabajo para HNC

## Fuente y alcance

- Usa `sprints-hnc/00-contexto.md` como resumen de trabajo y verifica cualquier requisito ambiguo contra el enunciado original antes de implementarlo.
- Trabaja únicamente en el sprint solicitado y conserva trazabilidad entre requisito, criterio de aceptación, prueba y resultado observado.
- El stack propuesto es ASP.NET Core 10, Razor Pages, EF Core, Identity y SQLite; confirma versiones y compatibilidad en el Sprint 2 antes de tratarlo como decisión final.

## Colaboración

- `sawfish` es el repositorio y árbol de trabajo compartido. No desarrolles el mismo proyecto en `ghostshark` ni en worktrees separados.
- Coordina cambios en este árbol de forma secuencial: acuerda primero los contratos; Codex implementa dominio, persistencia, autenticación, manejadores y pruebas; el asistente revisa requisitos y arquitectura y trabaja UX/accesibilidad de las vistas Razor después.
- la persona responsable decide reglas de negocio, revisa personalmente los cambios y autoriza publicación y entrega.
- No atribuyas a la persona responsable revisiones o pruebas que no haya realizado.

## Calidad y seguridad

- Usa datos sintéticos. No agregues datos personales reales, credenciales, secretos, bases locales ni fotos de prueba al repositorio.
- Valida las reglas en el servidor y añade restricciones de base de datos cuando correspondan; no confíes solo en validación de interfaz.
- Protege páginas y archivos privados; documenta expiración y persistencia de cookies y claves de Data Protection.
- Informa qué pruebas se ejecutaron y sus resultados reales. No declares una verificación como aprobada si no se ejecutó.

## Sprints y Git

- Cierra cada sprint con un commit dedicado que incluya únicamente su incremento revisado. Usa mensajes descriptivos, por ejemplo `docs(sprint-1): preparar alcance y backlog`.
- No mezcles trabajo de sprints distintos ni modifiques el historial existente.
- Antes de cerrar el sprint, revisa el diff, los criterios de aceptación y el estado del repositorio.
- No publiques el repositorio ni envíes el formulario sin autorización expresa de la persona responsable.
