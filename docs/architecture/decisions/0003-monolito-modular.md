# ADR-0003: Monolito modular

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

El proyecto lo desarrolla una sola persona, tiene un dominio acotado y busca un despliegue sencillo y barato en su primera etapa. Al mismo tiempo, es un producto que podría crecer, por lo que la estructura no debe impedir separar partes más adelante.

## Decisión

Construir un **monolito modular**: un único despliegue, con módulos delimitados (Catalog, Inventory, Identity/Tenancy, Audit). Cada módulo es una carpeta con su propio namespace en cada capa y no consulta directamente las tablas de otro módulo, sino a través de su interfaz.

## Alternativas consideradas

- **Microservicios:** descartados por la complejidad operativa (red, despliegues múltiples, consistencia distribuida) que no se justifica sin una necesidad medible.
- **Monolito sin estructura modular:** más rápido al inicio, pero con alto riesgo de acoplamiento y de dificultar la evolución.

## Consecuencias positivas

- Un solo despliegue, menor costo y diagnóstico más sencillo.
- Transacciones locales entre módulos (por ejemplo, saldo y movimiento).
- Los límites claros permiten extraer un módulo a un servicio si hay una razón medible.

## Consecuencias negativas y riesgos

- Los límites entre módulos dependen de la disciplina, no de una barrera física.
- Todo el sistema escala como una unidad.

## Cómo se validará

- Pruebas de arquitectura (NetArchTest o ArchUnitNET) que comprueben las dependencias permitidas.
- Revisar si un módulo necesita escalado o despliegue independiente.
