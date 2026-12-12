# ADR-0006: Movimientos de inventario inmutables

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

Un sistema de inventario debe poder explicar cómo llegó cada saldo a su valor actual. Editar o borrar registros históricos destruye la trazabilidad y dificulta la auditoría y la conciliación.

## Decisión

Todo cambio de existencias produce un **`InventoryMovement` inmutable**. Los movimientos no se editan ni se borran físicamente. Los errores se corrigen con **movimientos compensatorios** (reversión, RF-19), enlazados al original; un movimiento no puede revertirse dos veces.

Las cantidades de los movimientos son siempre positivas y es el tipo de movimiento (entrada, salida, ajuste, transferencia, reversión) el que determina el efecto sobre el saldo. El saldo y el movimiento se actualizan en la misma transacción.

## Alternativas consideradas

- **Movimientos editables:** más simple, pero sin trazabilidad confiable.
- **Borrado lógico de movimientos:** conserva el dato, pero permite ocultar el historial y complica la conciliación.
- **Event sourcing completo:** potente, pero con una complejidad desproporcionada para el MVP.

## Consecuencias positivas

- Auditoría y trazabilidad completas.
- Se puede reconciliar el saldo contra la suma de movimientos.
- Modelo simple de razonar.

## Consecuencias negativas y riesgos

- Corregir un error requiere un movimiento adicional, no una edición.
- La tabla de movimientos solo crece; requiere índices y paginación por cursor.

## Cómo se validará

- Pruebas que verifiquen que no existe ninguna operación de actualización ni borrado de movimientos.
- Job de reconciliación (saldo frente a suma de movimientos) y pruebas que verifiquen ambos.
- Esta decisión no debería cambiar; se amplía con correcciones compensatorias.
