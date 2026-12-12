# ADR-0001: .NET 10 LTS como plataforma

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

Se necesita una plataforma para construir una API REST que sirva como portafolio para vacantes de desarrollador .NET junior y como base de un posible producto comercial. El proyecto es nuevo, por lo que puede adoptar la versión más reciente con soporte de largo plazo sin cargar con código heredado.

## Decisión

Usar **C# 14 sobre .NET 10 (LTS)** con ASP.NET Core 10 y EF Core 10. Fijar el SDK con `global.json` y gestionar las versiones de paquetes de forma central (`Directory.Packages.props`).

## Alternativas consideradas

- **.NET 8 LTS:** más antiguo; su ventana de soporte termina antes y no aporta ventajas para un proyecto nuevo.
- **Versiones STS (no LTS):** soporte más corto, lo que obligaría a migraciones frecuentes.
- **Otros ecosistemas (Node.js, Java, Python):** descartados porque el objetivo es demostrar competencia en .NET.

## Consecuencias positivas

- Soporte de largo plazo y ecosistema actual.
- Acceso a las mejoras recientes de rendimiento, OpenAPI integrado y características de C# 14.
- Alineado con el objetivo de portafolio.

## Consecuencias negativas y riesgos

- Algunos paquetes de terceros pueden tardar en soportar la versión más reciente.
- La documentación y los ejemplos de la comunidad pueden estar todavía basados en versiones anteriores.

## Cómo se validará

- Antes de instalar paquetes, revisar las matrices oficiales de compatibilidad de .NET, EF Core y el proveedor de PostgreSQL.
- Revisar la política de soporte de .NET antes de pasar a producción.
- Revisar esta decisión si la política de soporte cambia.
