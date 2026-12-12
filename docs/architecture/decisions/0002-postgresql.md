# ADR-0002: PostgreSQL como base de datos

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

El inventario exige integridad: saldos consistentes, movimientos trazables, restricciones de unicidad por empresa y operaciones atómicas. El modelo es claramente relacional y las reglas críticas (por ejemplo, saldo no negativo) conviene reforzarlas en la propia base de datos.

## Decisión

Usar **PostgreSQL** como única base de datos transaccional. Apoyarse en sus restricciones (`CHECK`, claves foráneas compuestas, índices únicos) como defensa en profundidad, además de la validación en código.

## Alternativas consideradas

- **SQL Server:** muy integrado con .NET, pero con costos de licencia y menor portabilidad entre nubes y entornos locales.
- **MySQL/MariaDB:** válida, pero con un conjunto de características de restricciones y tipos menos rico para este caso.
- **Base de datos NoSQL (por ejemplo, MongoDB):** pierde garantías relacionales y transaccionales que el dominio necesita.

## Consecuencias positivas

- Código abierto, sin costo de licencia y con ofertas administradas en las principales nubes.
- Transacciones y restricciones robustas.
- Fácil de levantar localmente con Docker.
- Mercado laboral que valora la experiencia con PostgreSQL.

## Consecuencias negativas y riesgos

- Las características específicas de PostgreSQL (por ejemplo, `xmin`, `ON CONFLICT`, Row-Level Security) acoplan parte de la solución a este motor.
- Se debe operar y respaldar correctamente la base de datos administrada.

## Cómo se validará

- Las pruebas de integración se ejecutan contra PostgreSQL real (Testcontainers), no contra InMemory.
- Se prueba la restauración de un backup antes del MVP.
- Revisar si una necesidad concreta exige otro motor.
