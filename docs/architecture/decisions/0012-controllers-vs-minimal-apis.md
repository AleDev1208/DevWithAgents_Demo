# ADR-0012: Controllers para definir los endpoints

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

ASP.NET Core permite definir endpoints con **Controllers** (clases con atributos y convenciones) o con **Minimal APIs** (funciones registradas con `MapGet`, `MapPost`, etc., agrupadas con `MapGroup`). Ambos estilos son compatibles con OpenAPI, autenticación, autorización por políticas y `ProblemDetails`.

Según ADR-0004, la lógica de negocio vive en Domain y Application, no en la capa HTTP; la elección afecta solo a la forma de exponer los casos de uso. El proyecto sirve además como portafolio para vacantes de desarrollador .NET junior.

## Decisión

Usar **Controllers** (`[ApiController]`) en el proyecto Api, con un controlador por recurso dentro de `Api/Controllers/`.

Reglas de uso:

- Los controladores son **delgados**: reciben el DTO, invocan el caso de uso (handler de Application) y traducen el resultado a HTTP. No contienen reglas de negocio ni acceden a `DbContext`.
- La autorización se declara con políticas (`[Authorize(Policy = ...)]`).
- Los errores se devuelven como `ProblemDetails` con código de error estable (RNF-17), mediante un manejador global de excepciones.
- Las rutas llevan versión (`/api/v1/...`). El mecanismo concreto de versionado se decide al implementar.
- No se exponen entidades EF ni de dominio; solo DTOs.

## Alternativas consideradas

- **Minimal APIs:** menos código, arranque más ligero y buen encaje con handlers por caso de uso. Se descartan por ahora porque son menos habituales en las ofertas de trabajo junior .NET y, sin convenciones propias, la organización de los endpoints depende de la disciplina del equipo.
- **Enfoque híbrido:** mezcla ambos estilos. Se descarta para mantener un único estilo coherente.

## Consecuencias positivas

- Estilo reconocible por la mayoría de equipos .NET, útil para el portafolio.
- Convenciones claras por recurso, con filtros, atributos y model binding maduros.
- Como la lógica está en Application, migrar a Minimal APIs más adelante afectaría solo a la capa Api.

## Consecuencias negativas y riesgos

- Algo más de ceremonia y código que con Minimal APIs.
- Riesgo de que los controladores acumulen lógica si no se cuida; se mitiga con revisiones y pruebas de arquitectura.

## Cómo se validará

- Pruebas de arquitectura: los controladores no dependen de Infrastructure ni de Domain.Entities, solo de Application y DTOs.
- Pruebas de integración sobre los endpoints (códigos HTTP, `ProblemDetails`, autorización).
- Revisar la decisión si cambian el equipo o los requisitos.
