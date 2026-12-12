# ADR-0011: Tipo de cantidades

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

Los saldos y movimientos de inventario son el dato central del sistema. Según el negocio, un producto puede venderse por unidades indivisibles (piezas, cajas) o por medidas continuas (kilogramos, litros, metros). Además, la regla de negocio 8 prohíbe usar `float` o `double` para dinero y cantidades.

La tabla de movimientos es la que más crece (ADR-0006), por lo que cambiar el tipo de su columna después sería una migración costosa.

## Decisión

Representar toda cantidad como **`decimal` en C# y `numeric(18,3)` en PostgreSQL**, y hacer que cada **unidad de medida** defina si admite fracciones.

- Existe una unidad de medida por producto (por ejemplo, pieza, kilogramo, litro) con un indicador `AllowsFractions`.
- Si la unidad no admite fracciones, el dominio **rechaza** cantidades con parte decimal.
- La escala máxima es de 3 decimales. Una cantidad con más decimales se **rechaza**; no se redondea en silencio.
- Las cantidades de los movimientos son siempre positivas (`CHECK (quantity > 0)`); el tipo de movimiento determina el efecto (ADR-0006).
- Los saldos mantienen `CHECK (quantity >= 0)` (ADR-0009).
- No se usa `float` ni `double` en ningún punto del sistema.
- El valor se encapsula en un tipo del dominio (value object `Quantity`) para concentrar sus reglas y no repetirlas en cada caso de uso.
- El costo unitario y los importes monetarios se definen aparte; esta decisión solo cubre las cantidades.

## Alternativas consideradas

- **Solo enteros (`int`/`bigint`):** lo más simple y sin errores de redondeo, pero no sirve para productos a granel. Si el negocio objetivo los necesitara, habría que migrar la columna de la tabla más grande.
- **Entero en la unidad mínima (escalado):** aritmética entera exacta, pero más difícil de entender, consultar y explicar, con conversiones constantes en la API y los reportes.
- **`double`/`float`:** descartado por los errores de representación binaria.

## Consecuencias positivas

- Cubre productos por pieza y por medida sin migrar después.
- Aritmética decimal exacta con la escala acordada.
- Las reglas de fracciones viven en un solo lugar (el value object y la unidad de medida).

## Consecuencias negativas y riesgos

- La regla de fracciones se valida en el dominio, no solo en la base de datos; debe cubrirse con pruebas.
- Cambiar la unidad de medida de un producto que ya tiene movimientos podría invalidar el historial (por ejemplo, de kilogramos a piezas). Se debe restringir ese cambio cuando existan movimientos; la regla exacta se define al implementar el catálogo.
- Los clientes que consuman la API desde JavaScript pueden perder precisión con números decimales grandes. Se documentará el formato y el rango admitido en el contrato OpenAPI.
- Hay que definir el rango máximo (con `numeric(18,3)`, hasta 15 dígitos enteros).

## Cómo se validará

- Pruebas unitarias del value object `Quantity`: rechaza negativos, cero en movimientos, más de 3 decimales y fracciones en unidades indivisibles.
- Pruebas de integración contra PostgreSQL real: ida y vuelta de valores con 3 decimales sin pérdida y rechazo por `CHECK` de cantidades inválidas.
- Revisar la decisión si resulta que todas las unidades del negocio objetivo son indivisibles.
