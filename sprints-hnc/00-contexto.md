# Contexto de la prueba de HNC

## Postulación

la persona responsable  postuló a una vacante de desarrollo de software. El chat anterior se centró en [proceso previo omitido] y en un CV adaptado a sistemas. El correo de avance identifica esta etapa como **Practicante de desarrollo de software con IA, área de TI de HNC**. Usa este nombre y el enunciado adjunto para organizar la prueba.

la persona responsable estudió Diseño y Desarrollo de Software en [instituci?n omitida] y tiene experiencia académica con C#, ASP.NET Core y SQL Server en un [proyecto omitido]. En el chat anterior también trabajó ejemplos de pruebas y documentación de [proyecto anterior omitido], y de consumo de APIs en una [proyecto omitido]. El antecedente en C# y desarrollo web orienta el stack. Para la sustentación, cita únicamente experiencias propias que puedas explicar y verificar.

## Problema

Una empresa pequeña gestiona sus clientes y proveedores en hojas de cálculo. Ya pierde datos, tiene duplicados y cualquiera puede consultar los registros. Necesita un directorio web interno que centralice la información y controle el acceso.

## Requisitos del ejercicio

| ID | Pista de HNC | Alcance |
| --- | --- | --- |
| R1 | Contactos | Crear, ver, buscar, editar y eliminar. Cada ficha incluye nombres, apellidos, DNI, uno o más teléfonos, uno o más correos y foto. |
| R2 | Reglas de negocio | Definir y justificar reglas útiles. Aplicarlas en el servidor. El enunciado sugiere decidir sobre duplicados de DNI, teléfonos peruanos, archivos y cantidad mínima de medios. |
| R3 | Inicio de sesión persistente | Solo ingresan usuarios registrados. La sesión se mantiene al recargar o al volver al día siguiente, hasta cerrar sesión según el enunciado. Documentar cualquier límite técnico o política de expiración que se adopte. |
| R4 | Seguridad | Proteger contraseñas, páginas, archivos y datos personales. Mantener las claves fuera del repositorio. |
| R5 | Monolito y base relacional | Pantallas y servidor en un solo proyecto con una base de datos relacional. El stack es libre. |
| R6 | Agentes y Git | Desarrollar con un agente o framework de agentes. Versionar sus instrucciones o especificaciones. Hacer commits pequeños y descriptivos conforme avanza el trabajo y conservar el historial. |
| R7 | Propuesta propia | Justificar una mejora útil, una prueba, un riesgo atendido o una decisión de alcance. HNC valora el criterio. |

HNC admite Codex y evalúa qué decidió la persona responsable, cómo revisó lo que generó la IA y cómo verificó el comportamiento. La revisión humana es obligatoria. Si hay entrevista, la persona responsable debe poder explicar cualquier parte, incluido el código generado. Conserva evidencia reproducible de las pruebas y anota un caso real de una propuesta de IA que corregiste o descartaste. Distingue la revisión del agente y la revisión personal.

## Propuesta de partida

- **Stack propuesto.** ASP.NET Core 10, Razor Pages, Entity Framework Core, Identity y SQLite. El Sprint 2 confirma versiones, compatibilidad y decisiones en función del entorno. La aplicación se mantiene en un solo proyecto web.
- **Integridad de datos.** DNI único de ocho dígitos y al menos un teléfono y un correo válidos. Define los formatos admitidos y su normalización. Una foto es obligatoria en un alta y puede reemplazarse al editar.
- **Clasificación.** Cliente, proveedor o ambos, con filtro en el listado.
- **Aviso de coincidencias.** Advertir si un teléfono o correo normalizado aparece en otra ficha. Permitir el guardado de un medio compartido legítimo.
- **Bitácora.** Registrar altas, cambios y bajas con operador, fecha, acción e identificador de ficha. Evitar copiar DNI, correos, teléfonos y fotografías al registro de auditoría.

## Entrega solicitada

- **Plazo.** El correo otorga 72 horas y fija el cierre el **13/12/2026 a las 09:03, hora de Lima**.
- **Repositorio público de GitHub.** Código, historial de commits, archivos de instrucciones del agente como `AGENTS.md` y README.
- **ZIP del proyecto.** Hasta 100 MB. Excluir dependencias instaladas, archivos `.env` con claves, bases locales, fotos subidas, claves, credenciales y artefactos generados. Incluir un `.env.example` sin secretos cuando corresponda.
- **README.** Explicar instalación, creación de la base y de un usuario de prueba, reglas y sus motivos, decisiones de stack y datos, sesión y seguridad, uso de IA y una corrección o descarte real, verificación y mejoras futuras.
- **Formulario.** Adjuntar el enlace público y el ZIP con el mismo correo de postulación. Google pide inicio de sesión para subir el archivo. [Formulario de entrega de HNC](https://forms.gle/bTofKRQjhrnKMHq78).
- **Evaluación.** Reglas y validaciones, seguridad y persistencia de sesión, diseño y orden del monolito, revisión del trabajo con agentes, calidad del historial y valor de la propuesta propia.

Fuentes de trabajo: correo de Reclutamiento de HNC y enunciado original en Word compartidos por la persona responsable. Este documento conserva el contenido operativo de ambos en Markdown. El archivo original no se incluye en el repositorio; coteja esta transcripción contra la copia local antes de cerrar el Sprint 1.
