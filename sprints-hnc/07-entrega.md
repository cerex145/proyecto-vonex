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

**Commit sugerido.** `test(sprint-7): verificar el flujo y preparar la entrega`

## Prompt

```text
Ejecuta solo el Sprint 7. Prueba desde una copia limpia y corrige fallos dentro
del alcance. Completa el README y registra verificación reproducible. Describe
la intervención real de Codex, con evidencia, y deja para mí la revisión personal
que HNC exige. Prepara preguntas de sustentación y un ZIP del commit de entrega.
Inspecciona su contenido y tamaño. Deja el repositorio y ZIP listos para mi
aprobación antes de publicación o envío.
```
