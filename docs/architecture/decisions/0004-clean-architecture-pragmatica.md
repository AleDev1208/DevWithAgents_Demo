# ADR-0004: Clean Architecture pragmática

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

Las reglas de negocio del inventario (saldos, movimientos, invariantes) deben poder probarse y evolucionar sin depender del framework web, de EF Core ni de servicios en la nube. Al mismo tiempo, el exceso de capas y abstracciones aumenta el costo y puede perjudicar la legibilidad.

## Decisión

Organizar la solución en cuatro proyectos con dependencias que apuntan hacia el dominio:

- **Domain:** entidades, value objects e invariantes; sin dependencias externas.
- **Application:** casos de uso e interfaces (puertos); depende de Domain.
- **Infrastructure:** EF Core, PostgreSQL, identidad y servicios externos; implementa las interfaces de Application.
- **Api:** HTTP, autenticación, serialización y composición de dependencias.

Se aplica de forma **pragmática**: una abstracción (Repository, Specification, eventos, CQRS) solo se introduce si reduce acoplamiento o expresa una regla difícil de mantener de otro modo. No se envuelve cada `DbSet` mecánicamente.

## Alternativas consideradas

- **Arquitectura en N capas tradicional:** más simple, pero la capa de negocio tiende a depender de la de datos.
- **Vertical Slice puro:** muy productivo, pero se prefiere un dominio explícito para demostrar el modelado de reglas.
- **Clean Architecture estricta con todos los patrones:** más ceremonia de la que el proyecto necesita.

## Consecuencias positivas

- Reglas de negocio aisladas y fáciles de probar.
- Infraestructura reemplazable (por ejemplo, el proveedor de identidad).
- Estructura reconocible por otros desarrolladores.

## Consecuencias negativas y riesgos

- Más proyectos y archivos que un enfoque simple.
- Riesgo de sobreingeniería si se abusa de las abstracciones.

## Cómo se validará

- Pruebas de arquitectura que verifiquen que Domain no depende de Infrastructure ni de Api.
- Revisar en cada PR que cada abstracción nueva tenga un motivo concreto.
- Revisar la decisión si las capas añaden más complejidad que valor.
