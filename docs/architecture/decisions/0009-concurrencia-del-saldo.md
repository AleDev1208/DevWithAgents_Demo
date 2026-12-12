# ADR-0009: Estrategia de concurrencia del saldo

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

Varias solicitudes pueden modificar a la vez el saldo del mismo producto en el mismo almacén. Ejemplo: quedan 10 unidades y dos usuarios intentan retirar 7 al mismo tiempo. Si cada solicitud lee el saldo, valida en memoria y luego guarda, ambas pueden ver 10, ambas aceptar la salida y el saldo quedar en un valor incorrecto o negativo.

Las reglas de negocio 2, 5 y 6 exigen que no haya saldos negativos, que saldo y movimiento se actualicen en la misma transacción y que no exista sobreventa. Una transacción por sí sola no evita esta condición de carrera: depende del nivel de aislamiento y de cómo se escriba la operación.

## Decisión

La validación de disponibilidad y el descuento del saldo se realizan en **una única sentencia SQL atómica** (UPDATE condicional), dentro de la misma transacción que inserta el movimiento:

```sql
UPDATE inventory_balances
SET quantity = quantity - @q
WHERE tenant_id = @t AND product_id = @p AND warehouse_id = @w
  AND quantity >= @q;
```

- Si la sentencia afecta **0 filas**, no hay existencias suficientes (o el saldo no existe): se aborta la transacción y se responde `409 Conflict` con el código de error `inventory.insufficient_stock`.
- Si afecta 1 fila, se inserta el `InventoryMovement`, la entrada de auditoría y el registro de idempotencia, y se confirma la transacción.
- Se implementa con `ExecuteUpdateAsync` de EF Core (o SQL explícito si hace falta), comprobando el número de filas afectadas.
- **Entradas:** se incrementa el saldo con un *upsert* (`INSERT ... ON CONFLICT (tenant_id, product_id, warehouse_id) DO UPDATE SET quantity = inventory_balances.quantity + @q`), para cubrir el primer ingreso de un producto en un almacén.
- **Transferencias:** se actualizan los dos saldos en un **orden determinista** (por ejemplo, por `WarehouseId`) dentro de una única transacción, para evitar interbloqueos entre transferencias opuestas.
- **Defensa en profundidad:** restricción `CHECK (quantity >= 0)` en la tabla de saldos. Si un error de código intentara dejar un saldo negativo, la base de datos lo rechaza.
- Esta estrategia se combina con la idempotencia (`Idempotency-Key`, RNF-11): un reintento del mismo cliente no repite el descuento.

## Alternativas consideradas

- **Concurrencia optimista con `xmin` y reintentos:** se lee el saldo, se valida en el dominio y se guarda; si otro lo modificó, EF lanza una excepción de concurrencia y se reintenta. Mantiene toda la lógica en el dominio, pero obliga a programar reintentos, bajo contención produce muchos fallos y es más difícil de explicar y probar.
- **Bloqueo pesimista (`SELECT ... FOR UPDATE`):** bloquea la fila durante la transacción. Es sencillo de razonar, pero serializa las operaciones sobre el mismo saldo, añade riesgo de interbloqueos y exige SQL crudo.
- **Nivel de aislamiento `Serializable`:** correcto, pero con reintentos por fallos de serialización y un costo de rendimiento difícil de predecir.

## Consecuencias positivas

- No hay sobreventa ni saldos negativos aunque las solicitudes sean concurrentes.
- No requiere lógica de reintentos: el resultado es inmediato (éxito o `409`).
- Es fácil de demostrar con una prueba de concurrencia.
- La restricción `CHECK` protege incluso ante errores futuros de código.

## Consecuencias negativas y riesgos

- Parte de la regla de disponibilidad queda expresada en SQL y no solo en la entidad de dominio; hay que mantenerlas coherentes y cubrirlas con pruebas.
- Las operaciones de EF Core `ExecuteUpdate` no pasan por el `ChangeTracker` ni por los interceptores de `SaveChanges`; el filtro de tenant (`tenant_id` en el `WHERE`) debe aplicarse de forma explícita y probarse.
- Las transferencias requieren cuidado con el orden de actualización.
- Está acoplada a características de PostgreSQL (`ON CONFLICT`).

## Cómo se validará

- **Prueba de integración de referencia** contra PostgreSQL real (Testcontainers): lanzar 20 salidas concurrentes de 1 unidad sobre un saldo de 10 y verificar que exactamente 10 tienen éxito, 10 reciben `409` y el saldo final es 0.
- Prueba de transferencias opuestas concurrentes (A→B y B→A) sin interbloqueos.
- Prueba de que la restricción `CHECK` rechaza un saldo negativo insertado directamente.
- Prueba de aislamiento: una salida con `TenantId` distinto no modifica el saldo de otro tenant.
- Job de reconciliación (saldo frente a suma de movimientos).
- Revisar la decisión si la contención real exige otro enfoque.
