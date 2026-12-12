# Registro de decisiones arquitectónicas (ADR)

Cada decisión técnica relevante del proyecto se registra en un archivo propio, con el formato de [`0000-template.md`](0000-template.md).

## Reglas

- Un archivo por decisión, numerado de forma correlativa: `NNNN-titulo-corto.md`.
- Cada ADR se propone en su propio Pull Request, enlazado a su issue.
- Una decisión pasa a **Aceptada** solo cuando el responsable del proyecto la aprueba explícitamente.
- Un ADR aceptado no se edita para cambiar la decisión: se crea uno nuevo que lo **reemplaza**, y el anterior pasa a estado *Reemplazada* con un enlace al nuevo.
- Las correcciones de redacción que no cambian el sentido sí pueden editarse.

## Estados

`Propuesta` → `Aceptada` → `Reemplazada`

## Índice

| ADR | Decisión | Estado |
|---|---|---|
| [0001](0001-dotnet-10-lts.md) | .NET 10 LTS como plataforma | Aceptada |
| [0002](0002-postgresql.md) | PostgreSQL como base de datos | Aceptada |
| [0003](0003-monolito-modular.md) | Monolito modular | Aceptada |
| [0004](0004-clean-architecture-pragmatica.md) | Clean Architecture pragmática | Aceptada |
| [0005](0005-multi-tenancy-logico.md) | Multi-tenancy lógico en base de datos compartida | Aceptada |
| [0006](0006-movimientos-inmutables.md) | Movimientos de inventario inmutables | Aceptada |
| [0007](0007-docker-y-ci-cd.md) | Docker y CI/CD con GitHub Actions | Aceptada |
| [0008](0008-ef-core.md) | EF Core como ORM | Aceptada |
| [0009](0009-concurrencia-del-saldo.md) | Estrategia de concurrencia del saldo | Aceptada |
| [0010](0010-identidad-y-autenticacion.md) | Identidad y autenticación | Aceptada |
| [0011](0011-tipo-de-cantidades.md) | Tipo de cantidades | Aceptada |
| [0012](0012-controllers-vs-minimal-apis.md) | Controllers para definir los endpoints | Aceptada |

### Pendientes de decisión

Ninguna por ahora. Las nuevas decisiones se añaden al índice cuando se proponen.
