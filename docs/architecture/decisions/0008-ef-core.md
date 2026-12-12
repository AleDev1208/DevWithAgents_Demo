# ADR-0008: EF Core como ORM

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

Se necesita acceso a datos productivo, con migraciones, consultas tipadas y soporte para filtros globales, interceptores y tokens de concurrencia. Algunas operaciones críticas (por ejemplo, la actualización condicional del saldo) requieren control fino sobre el SQL.

## Decisión

Usar **Entity Framework Core 10** con el proveedor de PostgreSQL. Para operaciones críticas se usarán `ExecuteUpdateAsync` o SQL explícito cuando el SQL generado por LINQ no exprese la operación de forma segura. Las entidades EF no se exponen en la API: se usan DTOs.

## Alternativas consideradas

- **Dapper o ADO.NET:** máximo control del SQL, pero sin migraciones, filtros globales ni seguimiento de cambios; más código repetitivo.
- **ORM de terceros:** menor adopción en el ecosistema .NET.

## Consecuencias positivas

- Productividad e integración nativa con .NET.
- Migraciones, filtros globales de consulta e interceptores, útiles para el multi-tenancy.
- Amplia adopción en el mercado laboral.

## Consecuencias negativas y riesgos

- Un LINQ mal escrito puede generar consultas ineficientes.
- Hay que vigilar el SQL generado en las rutas críticas.

## Cómo se validará

- Las pruebas de integración usan PostgreSQL real.
- Revisar el SQL generado en las operaciones críticas de inventario.
- Revisar la decisión si consultas críticas requieren SQL especializado de forma generalizada.
