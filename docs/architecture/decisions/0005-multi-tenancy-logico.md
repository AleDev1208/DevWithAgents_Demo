# ADR-0005: Multi-tenancy lógico en base de datos compartida

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

La plataforma debe atender a varias empresas sin que ninguna acceda a los datos de otra. Una fuga de datos entre empresas es el mayor riesgo de seguridad del producto. El costo operativo inicial debe ser bajo.

## Decisión

Usar **una única base de datos PostgreSQL compartida con aislamiento lógico por `TenantId`**. El aislamiento se diseña desde la primera entidad y se aplica en varias capas:

1. El tenant se resuelve desde claims de una identidad validada, nunca desde el cuerpo de la petición.
2. Filtros globales de EF Core en todas las entidades del tenant.
3. Un interceptor de `SaveChanges` que asigna el `TenantId` y rechaza su modificación.
4. Claves foráneas compuestas que incluyen `TenantId`, para que la base de datos impida referenciar recursos de otro tenant.
5. Pruebas negativas de acceso cruzado. Un recurso de otro tenant responde `404`.

Row-Level Security de PostgreSQL se considerará como defensa adicional, nunca como sustituto de la autorización y las pruebas.

## Alternativas consideradas

- **Esquema por tenant:** mejor aislamiento, pero migraciones y operación más complejas.
- **Base de datos por tenant:** máximo aislamiento, pero costo y complejidad operativa altos para un producto inicial.

## Consecuencias positivas

- Costo y operación mínimos.
- Una sola migración y una sola base de datos que respaldar.
- Permite empezar de forma sencilla y evolucionar.

## Consecuencias negativas y riesgos

- Un olvido de filtro puede causar una fuga de datos; exige disciplina y pruebas.
- Un tenant con mucha carga puede afectar a los demás (vecino ruidoso).
- Algunos clientes pueden exigir contractualmente una base de datos separada.

## Cómo se validará

- Suite de pruebas de aislamiento entre tenants (lectura y escritura cruzadas).
- Revisión en cada PR de que toda entidad nueva incluya `TenantId` y su filtro.
- Revisar la decisión si requisitos regulatorios o contractuales exigen una base de datos separada.
