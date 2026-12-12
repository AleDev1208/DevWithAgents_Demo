# Inventory Management API
## Hoja de ruta, especificación técnica y registro de decisiones

**Tipo de producto:** API de gestión de inventario orientada a pequeñas y medianas empresas (SaaS B2B).  
**Stack principal:** C# 14, .NET 10 LTS, ASP.NET Core Web API, EF Core 10 y PostgreSQL.  
**Estado:** Documento de planificación. Las decisiones marcadas como *propuestas* deben validarse durante el análisis y la implementación, y se formalizan como ADR.

### Historial de cambios del documento

| Versión | Cambio |
|---|---|
| 0.1 | Documento inicial. |
| 0.2 | Se incorporan las brechas detectadas en la revisión (issue #1): RF-18 a RF-21, campos de trazabilidad, RNF-11 a RNF-20, sección de futuro, lista de librerías a evitar y reordenamiento de hitos (identidad y tenant isolation antes del inventario). |

---

## 1. Propósito y visión

Construir una API REST segura, mantenible y extensible para que una empresa administre productos, categorías, proveedores, almacenes y movimientos de inventario. El sistema debe mantener existencias consistentes, ofrecer trazabilidad de cada cambio y permitir que varias empresas utilicen la misma plataforma sin acceder a los datos de otras.

El proyecto tiene dos objetivos:

1. **Portafolio profesional:** demostrar competencias de backend .NET, modelado relacional, seguridad, pruebas, concurrencia, contenedores y despliegue.
2. **Producto potencialmente comercial:** establecer una base SaaS que pueda evolucionar a un servicio por suscripción.

### Principios de diseño

- Priorizar corrección e integridad de datos sobre optimizaciones prematuras.
- Mantener reglas de negocio fuera de controladores y detalles de infraestructura.
- Preferir un monolito modular antes que microservicios.
- Hacer explícitas las decisiones importantes y sus consecuencias.
- Automatizar compilación, pruebas y despliegue.
- No incorporar una tecnología sin un problema concreto que resuelva.
- El aislamiento entre tenants se diseña desde la primera entidad; nunca se añade a posteriori.

## 2. Alcance y usuarios

### Usuarios previstos

- **Propietario/administrador de empresa:** configura la organización, usuarios y almacenes.
- **Encargado de inventario:** registra entradas, salidas, ajustes y transferencias.
- **Consulta/auditor:** consulta existencias, movimientos y reportes sin modificar datos.
- **Administrador de plataforma:** gestiona tenants y operaciones globales; no debe tener acceso irrestricto a datos de negocio sin controles auditables.

### Alcance del MVP

Incluye:
- Autenticación y autorización.
- Alta de empresas/tenants y aislamiento de datos.
- Ciclo de vida de usuarios (invitación, cambio de rol, desactivación).
- Productos, categorías y proveedores.
- Uno o más almacenes (si se desea reducir alcance, iniciar con uno, pero modelar la relación de forma extensible).
- Entradas, salidas, ajustes, transferencias entre almacenes y reversiones de inventario.
- Consulta de existencias e historial.
- Validaciones, paginación, filtros y manejo consistente de errores.
- Pruebas automatizadas, documentación OpenAPI y despliegue.

No incluir inicialmente (ver sección 14, "Fuera del MVP y evolución futura"):
- Contabilidad completa.
- Compras y órdenes de compra complejas.
- Facturación fiscal.
- Integraciones ERP.
- Microservicios o Kubernetes.
- Predicción de demanda o analítica avanzada.
- Reservas, lotes, números de serie, conteo físico masivo y valoración contable de inventario.

## 3. Requerimientos funcionales

| ID | Requerimiento | Prioridad | Criterio de aceptación resumido |
|---|---|---:|---|
| RF-01 | Registro/inicio de sesión | Alta | Un usuario válido obtiene una sesión/token y uno inválido no accede. |
| RF-02 | Gestión de empresa/tenant | Alta | Cada usuario opera dentro de una empresa autorizada. |
| RF-03 | Usuarios y roles | Alta | Un administrador puede invitar/gestionar usuarios y asignar permisos. |
| RF-04 | CRUD de productos | Alta | Crear, consultar, actualizar y archivar productos. |
| RF-05 | Categorías | Alta | Gestionar categorías dentro de la empresa. |
| RF-06 | Proveedores | Media | Registrar y consultar proveedores asociados al tenant. |
| RF-07 | Almacenes | Media | Crear almacenes y consultar sus existencias. |
| RF-08 | Entrada de inventario | Alta | Una entrada incrementa existencias y genera un movimiento auditable. |
| RF-09 | Salida de inventario | Alta | Una salida descuenta existencias solo si hay cantidad disponible. |
| RF-10 | Ajustes | Alta | Un ajuste requiere motivo y deja trazabilidad. |
| RF-11 | Consulta de existencias | Alta | Consultar cantidad por producto y almacén. |
| RF-12 | Stock mínimo | Media | Identificar productos por debajo del umbral configurado por producto y almacén. |
| RF-13 | Historial de movimientos | Alta | Filtrar por producto, almacén, tipo, usuario y periodo. |
| RF-14 | Búsqueda y paginación | Alta | Consultas paginadas y filtros validados. |
| RF-15 | Reportes | Media | Obtener resúmenes por periodo, producto o almacén. |
| RF-16 | Exportación CSV | Media | Exportar resultados autorizados sin exponer otros tenants y sin permitir inyección de fórmulas. |
| RF-17 | Auditoría | Alta | Registrar actor, fecha, operación y entidad afectada. |
| RF-18 | Transferencia entre almacenes | Alta | Mueve existencias entre dos almacenes del mismo tenant en una sola transacción, con dos movimientos enlazados por un identificador de transferencia. |
| RF-19 | Reversión de movimiento | Alta | Crea un movimiento compensatorio enlazado al original; un movimiento no puede revertirse dos veces. |
| RF-20 | Alta de empresa (onboarding) | Alta | El registro crea el usuario propietario y su empresa en una operación atómica. |
| RF-21 | Ciclo de vida de usuarios | Alta | Invitación con token de un solo uso y expiración, aceptación, cambio de rol y desactivación; desactivar a un usuario revoca sus sesiones. |

### Reglas de negocio

1. El SKU debe ser único dentro de un tenant. Si el negocio requiere códigos globales, documentar esa regla.
2. No se permite una salida que deje existencias negativas, salvo que se defina explícitamente una política excepcional.
3. Toda modificación de existencias debe producir un movimiento inmutable.
4. No borrar físicamente movimientos históricos; corregir mediante movimientos compensatorios (RF-19).
5. Una operación de inventario debe actualizar el saldo y crear el movimiento en una misma transacción.
6. Las solicitudes concurrentes no deben permitir sobreventa ni saldos inconsistentes.
7. Cada consulta y comando debe estar limitado al tenant del usuario autenticado.
8. Los importes y cantidades deben usar tipos y precisión adecuados; no utilizar `float`/`double` para dinero.
9. Archivar productos es preferible a eliminarlos si ya tienen movimientos históricos.
10. Los ajustes deben exigir motivo y, opcionalmente, autorización de un rol superior.
11. Una transferencia requiere almacenes de origen y destino distintos, ambos activos y del mismo tenant.
12. Un movimiento revertido queda marcado y no puede revertirse nuevamente; la reversión de una salida no puede fallar por stock, pero la de una entrada sí si dejaría el saldo negativo.
13. Un almacén con existencias distintas de cero no puede archivarse.
14. Un producto archivado no admite nuevas entradas, pero sigue visible en el historial. Lo mismo aplica a categorías y proveedores archivados respecto a nuevas asociaciones.
15. El código de barras/GTIN, cuando existe, es único dentro del tenant.
16. Las operaciones que modifican inventario son idempotentes mediante una clave de idempotencia (ver RNF-11).

## 4. Requerimientos no funcionales

| ID | Requerimiento | Enfoque |
|---|---|---|
| RNF-01 | Seguridad | HTTPS, hash de contraseñas mediante proveedor de identidad, autorización por políticas, secretos fuera del repositorio. |
| RNF-02 | Aislamiento multi-tenant | Tenant derivado de identidad validada; nunca confiar en un `TenantId` arbitrario enviado por el cliente. |
| RNF-03 | Integridad | Restricciones de base de datos, transacciones y control de concurrencia. |
| RNF-04 | Rendimiento | Índices, paginación, proyecciones y consultas eficientes. |
| RNF-05 | Mantenibilidad | Capas y módulos con responsabilidades claras. |
| RNF-06 | Observabilidad | Logs estructurados, correlation ID, métricas y health checks. |
| RNF-07 | Disponibilidad | Despliegue reproducible, backups y procedimiento de restauración probado. |
| RNF-08 | Pruebas | Unitarias, integración y pruebas de autorización/tenant. |
| RNF-09 | Documentación | OpenAPI, README, diagramas y decisiones arquitectónicas. |
| RNF-10 | Escalabilidad | API sin estado local, compatible con múltiples instancias. |
| RNF-11 | Idempotencia | Encabezado `Idempotency-Key` obligatorio en entradas, salidas, ajustes, transferencias y reversiones; se guarda `(TenantId, Key)` con la respuesta para que un reintento no duplique movimientos. |
| RNF-12 | Control de concurrencia en catálogo | Tokens de concurrencia (`ETag`/`If-Match` sobre `xmin` de PostgreSQL); un conflicto responde `412`. |
| RNF-13 | Protección contra abuso | Rate limiting estricto en login y registro, y por tenant en el resto de endpoints. |
| RNF-14 | Autenticación completa | Política de contraseñas, bloqueo tras intentos fallidos, confirmación de email, access token de vida corta y refresh token rotativo, guardado como hash y revocable. |
| RNF-15 | Exportación segura | Neutralizar celdas CSV que comiencen con `=`, `+`, `-` o `@` (inyección de fórmulas). |
| RNF-16 | Endurecimiento HTTP | HSTS, encabezados de seguridad, CORS explícito, límite de tamaño de petición y errores sin stack traces en producción. |
| RNF-17 | Errores estables | `ProblemDetails` con un código de error estable (por ejemplo `inventory.insufficient_stock`) para que los clientes no dependan del texto del mensaje. |
| RNF-18 | Manejo del tiempo | Todo en UTC; el tenant define su zona horaria para reportes; el código usa `TimeProvider` para poder controlar la hora en pruebas. |
| RNF-19 | Multiinstancia | Claves de Data Protection persistidas fuera de la instancia (base de datos o almacenamiento compartido). |
| RNF-20 | Cadena de suministro | Escaneo de dependencias vulnerables, de secretos y análisis estático (Dependabot, CodeQL) en el pipeline. |

Definir objetivos cuantitativos después de medir: latencia p95, concurrencia esperada, volumen de productos y retención de auditoría. No declarar objetivos de rendimiento sin pruebas. Definir objetivos de recuperación (RPO/RTO) aunque sean modestos, por ejemplo RPO de 24 h y RTO de 4 h, y validarlos con una restauración real.

## 5. Stack tecnológico y justificación

| Área | Tecnología propuesta | Justificación |
|---|---|---|
| Lenguaje | C# 14 | Lenguaje principal y tipado estático del ecosistema .NET. |
| Runtime/framework | .NET 10 LTS / ASP.NET Core 10 | Versión LTS apropiada para un proyecto nuevo; revisar política de soporte antes de producción. |
| API | ASP.NET Core Web API | Middleware, routing, DI, autenticación y OpenAPI integrados. Endpoints con Controllers ([ADR-0012](architecture/decisions/0012-controllers-vs-minimal-apis.md)). |
| Persistencia | EF Core 10 | ORM integrado con .NET, migraciones y LINQ. |
| Base de datos | PostgreSQL | Relacional, transaccional, robusta y con buen soporte para índices y restricciones. |
| Validación | FluentValidation o validadores propios | Mantener validación de entrada clara; evitar duplicar reglas de dominio. Verificar la licencia vigente antes de adoptarla. |
| Casos de uso | Handlers propios registrados con DI | Evita dependencias con licencia comercial (ver más abajo). |
| Mapeo | Mapeo manual (métodos de extensión) | Explícito y sin dependencia con licencia comercial. |
| Identidad | ASP.NET Core Identity + JWT de acceso corto y refresh token rotativo, detrás de `IIdentityService` | No implementar criptografía ni gestión de contraseñas manualmente. Ver [ADR-0010](architecture/decisions/0010-identidad-y-autenticacion.md). |
| Autorización | Policies y roles/claims | Permisos expresivos por operación. |
| Logging | ILogger + Serilog si se necesita enriquecimiento/sinks | Logs estructurados y correlacionables. |
| Pruebas | xUnit (v3) | Pruebas unitarias e integración. |
| Aserciones | Aserciones de xUnit, Shouldly o AwesomeAssertions | Evitar FluentAssertions v8+ por su licencia comercial. |
| Dobles de prueba | NSubstitute cuando aporten valor | Aislar dependencias externas; preferir pruebas con implementaciones reales para integración. |
| Pruebas con DB real | Testcontainers (PostgreSQL) | El proveedor InMemory no reproduce restricciones ni comportamiento SQL. |
| Pruebas de arquitectura | NetArchTest o ArchUnitNET | Comprobar dependencias entre capas. |
| API docs | `Microsoft.AspNetCore.OpenApi` + Scalar | Contrato visible y fácil de probar; sin dependencia de Swashbuckle. |
| Contenedores | Docker / Docker Compose | Entornos consistentes y despliegue reproducible. |
| CI/CD | GitHub Actions | Build, tests, análisis y publicación automatizados. |
| Cloud | Azure App Service o Azure Container Apps | Operación administrada; elegir según necesidades de contenedores y escalado. |
| Secretos | Azure Key Vault o gestor equivalente | Evitar secretos en código y configuración versionada. |
| Archivos | Azure Blob Storage | Almacenar importaciones/exportaciones si se incorporan. |
| Monitoreo | Application Insights / OpenTelemetry | Trazas, métricas y diagnóstico. |

**Librerías a evitar o revisar por licencia:** MediatR, AutoMapper y FluentAssertions (v8 en adelante) pasaron a modelos de licencia comercial; Moq generó controversia por SponsorLink. Como el proyecto puede comercializarse, se prefieren alternativas sin riesgo de licencia. **Verificar el estado de licencia vigente de cada paquete antes de adoptarlo.**

**Nota de versiones:** fijar versiones compatibles en el archivo de solución y revisar las matrices oficiales de compatibilidad de .NET, EF Core y proveedor PostgreSQL antes de instalar paquetes. No actualizar dependencias de forma indiscriminada durante una entrega. Gestionar las versiones de paquetes de forma central (`Directory.Packages.props`).

## 6. Arquitectura propuesta

### Estilo arquitectónico

**Monolito modular con separación inspirada en Clean Architecture.**

No empezar con microservicios. Un único despliegue reduce costos y complejidad operacional, mientras que módulos bien delimitados permiten extraer servicios más adelante si hay una razón medible.

### Estructura de solución

```text
InventoryManagement.sln
├── src/
│   ├── InventoryManagement.Api/
│   │   ├── Controllers/
│   │   ├── Middleware/
│   │   ├── Authentication/
│   │   └── Program.cs
│   ├── InventoryManagement.Application/
│   │   ├── Products/
│   │   ├── Inventory/
│   │   ├── Suppliers/
│   │   ├── Warehouses/
│   │   ├── Abstractions/
│   │   └── Behaviors/
│   ├── InventoryManagement.Domain/
│   │   ├── Entities/
│   │   ├── ValueObjects/
│   │   ├── Enums/
│   │   ├── Events/
│   │   └── Exceptions/
│   └── InventoryManagement.Infrastructure/
│       ├── Persistence/
│       ├── Identity/
│       ├── Repositories/
│       └── ExternalServices/
└── tests/
    ├── InventoryManagement.UnitTests/
    ├── InventoryManagement.IntegrationTests/
    └── InventoryManagement.ArchitectureTests/
```

### Responsabilidades

- **Domain:** entidades, value objects, invariantes y reglas esenciales. No depende de EF Core, HTTP ni Azure.
- **Application:** casos de uso, contratos, autorización a nivel de operación y coordinación. No contiene detalles de SQL o HTTP.
- **Infrastructure:** EF Core, PostgreSQL, proveedor de identidad, correo y servicios externos.
- **API:** protocolo HTTP, autenticación, serialización, versionado y composición de dependencias.
- **Tests:** verifica comportamiento y límites arquitectónicos.

La dirección de dependencias debe apuntar hacia Domain. Application puede depender de Domain; Infrastructure implementa abstracciones definidas hacia dentro; API compone las dependencias.

Cada módulo (Catalog, Inventory, Identity/Tenancy, Audit) es una carpeta con su propio namespace en cada capa. Un módulo no consulta directamente las tablas de otro, sino a través de su interfaz.

### Patrones aplicables

| Patrón/práctica | Uso propuesto | Criterio |
|---|---|---|
| Dependency Injection | Registrar servicios y adaptadores | Usar DI integrada de ASP.NET Core. |
| Repository | Solo para consultas/agregados donde abstraiga persistencia útil | No envolver cada `DbSet` mecánicamente. |
| Unit of Work | Transacciones de casos de uso | `DbContext` ya implementa gran parte de este patrón. |
| Specification | Filtros reutilizables complejos | Introducir solo si hay repetición real. |
| Strategy | Políticas de valoración, cálculo o autorización variable | Evitar condicionales extensos cuando existan políticas intercambiables. |
| Factory | Crear movimientos válidos con invariantes | No usar una fábrica para cada entidad trivial. |
| Domain Events | Comunicar hechos como `StockBelowMinimum` | Mantener eventos internos; usar outbox si deben publicarse confiablemente. |
| CQRS ligero | Separar comandos y consultas por caso de uso | No requiere inicialmente bases de datos separadas ni broker. |
| Adapter | Integrar correo, almacenamiento o proveedores externos | Aislar APIs de terceros. |

**Precaución:** CQRS, Repository, Specification y eventos no son objetivos por sí mismos. Cada abstracción debe reducir acoplamiento o expresar una regla que de otro modo sería difícil de mantener.

### Calidad transversal desde el inicio

- `Directory.Build.props`: `Nullable` activado, advertencias como errores y analizadores de .NET.
- `Directory.Packages.props`: versiones de paquetes centralizadas.
- `global.json` para fijar el SDK y `.editorconfig` para el formato.

## 7. Modelo de dominio y datos inicial

Entidades candidatas:

- `Tenant`: empresa cliente, con zona horaria.
- `User`: identidad del usuario; puede pertenecer a uno o más tenants si el caso de uso lo requiere (en el MVP, uno solo).
- `TenantMembership`: pertenencia, rol y estado de usuario dentro de una empresa.
- `Invitation`: invitación a un tenant con token de un solo uso y expiración.
- `Product`: SKU, nombre, descripción, categoría, unidad, código de barras/GTIN opcional, umbral de stock mínimo por defecto y estado.
- `Category`: clasificación de productos.
- `Supplier`: proveedor.
- `Warehouse`: ubicación física/lógica de inventario.
- `InventoryBalance`: saldo actual por producto y almacén, con su umbral de stock mínimo.
- `InventoryMovement`: registro inmutable de entrada, salida, ajuste, transferencia o reversión.
- `IdempotencyRecord`: clave de idempotencia y respuesta guardada por tenant.
- `AuditEntry`: registro de acciones relevantes.

Campos de trazabilidad de `InventoryMovement`: tipo, cantidad (siempre positiva), `ProductId`, `WarehouseId`, `Reference` (factura o remisión), `Notes`, `SupplierId` opcional en entradas, `UnitCost` en entradas, `TransferId` en transferencias, `ReversesMovementId` en reversiones, usuario y fecha UTC.

Relaciones principales:

```text
Tenant 1 ── * TenantMembership * ── 1 User
Tenant 1 ── * Invitation
Tenant 1 ── * Product
Tenant 1 ── * Category
Tenant 1 ── * Supplier
Tenant 1 ── * Warehouse
Product 1 ── * InventoryMovement
Warehouse 1 ── * InventoryMovement
Product + Warehouse 1 ── 1 InventoryBalance
InventoryMovement 0..1 ── 1 InventoryMovement   (reversión)
```

### Decisiones de modelado que deben documentarse

- Unicidad compuesta: `(TenantId, SKU)` y `(TenantId, Barcode)` cuando exista.
- Saldo compuesto: `(TenantId, ProductId, WarehouseId)`.
- Claves foráneas compuestas que incluyan `TenantId`, para que la base de datos impida referenciar recursos de otro tenant.
- Cantidades como `decimal` (C#) y `numeric(18,3)` (PostgreSQL), con una unidad de medida que define si admite fracciones, según [ADR-0011](architecture/decisions/0011-tipo-de-cantidades.md).
- Movimientos con cantidad positiva y tipo que determina el efecto.
- Restricción `CHECK (quantity >= 0)` en el saldo como defensa en profundidad.
- Índices por tenant y campos habituales de búsqueda.
- Concurrencia del saldo: actualización condicional atómica (`UPDATE ... WHERE quantity >= @q`) y comprobación de filas afectadas, según [ADR-0009](architecture/decisions/0009-concurrencia-del-saldo.md). La concurrencia optimista (`xmin`) se usa en el catálogo (RNF-12), no en el saldo.
- Definir si el saldo se calcula desde movimientos o se mantiene como proyección/materialización transaccional. Para el MVP puede mantenerse `InventoryBalance` actualizado junto con el movimiento, con reconciliación periódica y pruebas que verifiquen ambos.

## 8. API: recursos y convenciones

Ejemplos orientativos; el contrato final debe salir de los casos de uso:

```http
POST   /api/v1/auth/register-company
POST   /api/v1/auth/login
POST   /api/v1/auth/refresh
POST   /api/v1/users/invitations
POST   /api/v1/users/invitations/{token}/accept
PATCH  /api/v1/users/{id}            # rol / desactivación

POST   /api/v1/products
GET    /api/v1/products
GET    /api/v1/products/{id}
PUT    /api/v1/products/{id}
DELETE /api/v1/products/{id}        # preferir archive/disable si hay historial

POST   /api/v1/inventory/receipts
POST   /api/v1/inventory/issues
POST   /api/v1/inventory/adjustments
POST   /api/v1/inventory/transfers
POST   /api/v1/inventory/movements/{id}/reversal
GET    /api/v1/inventory/balances
GET    /api/v1/inventory/movements

GET    /api/v1/suppliers
POST   /api/v1/suppliers
GET    /api/v1/warehouses
```

Convenciones:
- DTOs de entrada y salida; no exponer entidades EF directamente.
- Códigos HTTP coherentes (`201`, `200`, `204`, `400`, `401`, `403`, `404`, `409`, `412`, `422`, `429` según contrato).
- Errores con `ProblemDetails` y un código de error estable (RNF-17).
- Paginación limitada y ordenamiento por campos permitidos. Paginación por cursor (keyset) en el historial de movimientos, por ser una tabla que solo crece.
- Validación sintáctica en la frontera y reglas de negocio en Domain/Application.
- Versionado de API cuando haya clientes externos que requieran compatibilidad.
- `Idempotency-Key` obligatorio en operaciones que modifican inventario (RNF-11).
- Un recurso de otro tenant responde `404`, sin revelar su existencia.

## 9. Seguridad y multi-tenancy

### Modelo inicial

Usar una base de datos PostgreSQL compartida y aislamiento lógico por `TenantId`. Es una opción económica y simple para un SaaS inicial, pero requiere disciplina estricta.

Controles obligatorios:
1. Resolver tenant desde claims/contexto de identidad validado, no desde un valor arbitrario del body.
2. Aplicar tenant scope en consultas y comandos (filtros globales de EF Core).
3. Asignar `TenantId` y bloquear su modificación mediante un interceptor de `SaveChanges`.
4. Verificar pertenencia del recurso al tenant en cada operación.
5. Crear índices, restricciones y claves foráneas compuestas que incluyan `TenantId` donde corresponda.
6. Probar explícitamente intentos de acceso cruzado entre tenants.
7. No permitir que un rol de tenant cambie su propio `TenantId`.
8. Considerar Row-Level Security de PostgreSQL como defensa adicional, no como sustituto de autorización y pruebas.
9. Auditar acciones administrativas y accesos privilegiados.
10. Mantener un modelo de amenazas ligero (STRIDE) centrado en el acceso entre tenants y la escalada de rol: [threat-model.md](security/threat-model.md).

### Identidad

Para un producto real, valorar un proveedor OIDC administrado si se necesita MFA, recuperación de cuenta, SSO y menor carga operativa. Si se usa ASP.NET Core Identity, configurar correctamente hashing, confirmación, recuperación, bloqueo, MFA y políticas. Mantener la identidad detrás de una abstracción en Application para poder cambiar de proveedor.

**Decisión (ADR-0010):** para el MVP se usa ASP.NET Core Identity para usuarios y credenciales, y la API emite un JWT de acceso de vida corta (claims `tenant_id` y rol) y un refresh token rotativo guardado como hash. No se implementa criptografía propia, pero sí se emiten tokens propios, por lo que la firma, la rotación de claves y la revocación requieren controles específicos descritos en el [ADR-0010](architecture/decisions/0010-identidad-y-autenticacion.md). Si se necesita SSO o MFA administrado, se migrará a un proveedor OIDC.

## 10. Concurrencia e integridad de inventario

Es una de las partes técnicas más importantes del proyecto.

Caso: dos usuarios intentan retirar simultáneamente 7 unidades cuando solo quedan 10. Una lectura seguida de una actualización sin protección puede producir saldo incorrecto.

Diseñar la operación para que:
- Se ejecute dentro de una transacción.
- Compruebe y actualice el saldo de forma atómica o use control de concurrencia.
- Inserte el movimiento dentro de la misma transacción.
- Detecte conflictos y responda con un error de negocio recuperable (`409 Conflict`, por ejemplo).
- Tenga pruebas de integración con operaciones concurrentes.

No asumir que una transacción por sí sola evita todas las condiciones de carrera: elegir y probar el nivel de aislamiento, bloqueo o actualización condicional que corresponda al SQL generado.

**Prueba de referencia:** lanzar 20 salidas de 1 unidad concurrentes sobre un saldo de 10 y verificar que exactamente 10 tienen éxito y 10 reciben `409`, y que el saldo final es 0.

En las transferencias, bloquear o actualizar los dos saldos en un orden determinista (por ejemplo, por `WarehouseId`) para evitar interbloqueos.

## 11. Pruebas y calidad

### Tipos de pruebas

- **Unitarias:** invariantes de entidades, políticas y casos de uso.
- **Integración:** endpoints, EF Core, migraciones, transacciones y PostgreSQL real de prueba.
- **Autorización:** roles, policies y aislamiento entre tenants.
- **Concurrencia:** movimientos simultáneos sobre el mismo saldo.
- **Idempotencia:** el mismo `Idempotency-Key` repetido produce un solo movimiento.
- **Contrato/API:** códigos HTTP, validación y esquema OpenAPI.
- **Arquitectura:** comprobar que Domain no dependa de Infrastructure/API.
- **End-to-end (opcional):** flujos principales desde un cliente.

Preferir PostgreSQL en contenedor para pruebas de integración. El proveedor InMemory de EF Core no reproduce fielmente restricciones, transacciones ni comportamiento SQL.

### Criterios de salida del MVP

- `dotnet build` exitoso.
- Todas las pruebas automatizadas pasan.
- Migraciones aplicables a una base limpia.
- Flujos críticos probados contra PostgreSQL.
- Pruebas de tenant isolation pasan.
- No hay secretos en Git.
- OpenAPI refleja endpoints reales.
- Docker permite levantar el sistema siguiendo el README.
- Logs no exponen contraseñas, tokens ni datos sensibles.
- Backups y restauración están documentados y se probó una restauración.
- Escaneo de dependencias vulnerables sin hallazgos críticos abiertos.

No fijar un porcentaje de cobertura como único indicador. Priorizar cobertura de reglas críticas y rutas de error.

## 12. Despliegue y operación

### Entorno local

- Docker Compose: API + PostgreSQL.
- Archivo `.env` local excluido de Git.
- Migraciones controladas.
- Datos de demostración separados de producción.

### Producción inicial

Arquitectura sugerida:
- API en Azure App Service o Azure Container Apps.
- PostgreSQL administrado.
- Azure Key Vault para secretos.
- Azure Blob Storage para archivos si se necesitan.
- Application Insights/OpenTelemetry para observabilidad.
- GitHub Actions para CI/CD.
- Dominio y HTTPS.

Seleccionar el servicio después de comparar costos, regiones disponibles, soporte de contenedores, escalado, backups y límites. No prometer disponibilidad sin definir el plan contratado.

### Pipeline CI/CD

1. Restaurar dependencias.
2. Compilar en Release.
3. Ejecutar pruebas unitarias.
4. Ejecutar pruebas de integración.
5. Analizar dependencias, secretos y vulnerabilidades.
6. Construir imagen Docker.
7. Publicar artefacto/imagen.
8. Desplegar a staging.
9. Ejecutar smoke tests.
10. Aprobar y desplegar a producción.
11. Ejecutar migraciones con un proceso controlado (por ejemplo, un migration bundle en el pipeline, no al arrancar la aplicación) y compatible con despliegues graduales.

### Operación

- Health checks de liveness/readiness.
- Logs estructurados con correlation ID.
- Métricas de latencia, errores y conexiones a DB.
- Alertas sobre fallos y uso de recursos.
- Backups automáticos y pruebas de restauración.
- Política de retención de auditoría.
- Job de reconciliación periódica (saldo frente a suma de movimientos).
- Procedimiento de rollback.
- Gestión de incidentes y rotación de secretos.

## 13. Flujo de trabajo y control de versiones

El proyecto se trata como un producto profesional, aunque lo desarrolle una sola persona:

- **Issue por unidad de trabajo**, con criterios de aceptación, labels y milestone (un milestone por fase).
- **Rama por issue**, con el formato `tipo/numero-descripcion-corta` (por ejemplo `feat/12-inventory-receipt`).
- **Commits pequeños** siguiendo Conventional Commits (`feat`, `fix`, `docs`, `test`, `chore`, `refactor`).
- **Pull request** con descripción, forma de prueba y `Closes #N`; ningún commit directo a `main`.
- **`main` protegida**: PR obligatorio, CI en verde, sin force push.
- **Squash merge** y borrado automático de la rama.
- **Un ADR por PR**, para que el historial muestre cuándo y por qué se tomó cada decisión.
- **Versionado semántico**, tags y GitHub Releases al cierre de cada fase relevante, con un `CHANGELOG.md`.
- Dependabot, secret scanning y push protection activados.

## 14. Estrategia SaaS y comercialización

### Modelo inicial

Suscripción por empresa, con planes que limiten capacidades (por ejemplo, número de usuarios, productos o almacenes). No implementar cobros hasta validar el producto con usuarios potenciales. Modelar los planes como una tabla aparte para poder introducirlos sin migraciones traumáticas.

Antes de comercializar:
- Entrevistar a negocios objetivo y validar su flujo real.
- Definir soporte, SLA y política de disponibilidad.
- Definir términos de servicio, privacidad y retención de datos.
- Evaluar obligaciones tributarias y facturación aplicables al mercado objetivo.
- Diseñar exportación y eliminación de datos por tenant.
- Definir recuperación de cuenta y soporte.
- Calcular costo por tenant y margen por plan.
- Evaluar pasarela de pagos que opere en los países objetivo.

No asumir que Stripe u otro proveedor está disponible para cualquier país o entidad legal; confirmar requisitos y disponibilidad antes de integrar.

### Evolución técnica

**Etapa 1 — MVP:** monolito modular, PostgreSQL, una instancia, logs y backups.  
**Etapa 2 — Crecimiento:** varias instancias stateless, caché solo si las métricas la justifican, workers para tareas lentas y cola para eventos asíncronos.  
**Etapa 3 — Escala:** separar módulos como servicios únicamente cuando necesiten despliegue, escalado o aislamiento independientes. Kubernetes solo si la complejidad operativa lo justifica.

### Fuera del MVP y evolución futura

Funcionalidades que se documentan pero no se implementan en el MVP. El modelo debe diseñarse para no bloquearlas:

| Funcionalidad | Qué se prepara desde el MVP |
|---|---|
| Reservas (stock disponible frente a físico) | `InventoryBalance` extensible con una cantidad reservada. |
| Lotes y fechas de vencimiento | `MovementType` y movimientos extensibles; no asumir un único saldo por producto-almacén en la API pública. |
| Números de serie | Idem. |
| Conteo físico masivo | Los ajustes ya exigen motivo y trazabilidad. |
| Importación CSV de productos | Validadores reutilizables y `Idempotency-Key`. |
| Alertas por email de stock bajo | El evento `StockBelowMinimum` ya está previsto. |
| Límites por plan de suscripción | Planes como tabla aparte. |
| Valoración de inventario (costo promedio, FIFO) | `UnitCost` guardado en cada entrada desde el día 1; patrón Strategy para la política de valoración. |

## 15. Plan de implementación por hitos

El orden prioriza la identidad y el aislamiento entre tenants **antes** de implementar el inventario completo, para no añadir seguridad a código ya escrito. Cada hito corresponde a un milestone de GitHub y se divide en issues con su propia rama y PR.

| Hito | Fase | Trabajo | Entregable verificable |
|---|---|---|---|
| H0 | F0 | Validar alcance, actores y reglas; ADR iniciales; threat model; backlog | Especificación y backlog |
| H1 | F1 | Solución, proyectos, convenciones, Docker Compose, health checks, logging y CI básico | `docker compose up` levanta API y DB; CI verde |
| H2 | F2 | Dominio con `TenantId` desde el inicio, invariantes, `ITenantContext` (tenant fijo de desarrollo), EF Core, filtros globales, interceptor, claves foráneas compuestas, migraciones, pruebas de arquitectura | Migración aplicable a base limpia; pruebas verdes |
| H3 | F3 | Slice vertical: crear producto y almacén, registrar entrada y consultar saldo, con idempotencia | Flujo probado contra PostgreSQL (`v0.1.0`) |
| H4 | F4 | Identidad, registro de empresa, roles y policies, invitaciones; reemplazar el tenant fijo por el claim | Suite de autorización y aislamiento entre tenants |
| H5 | F5 | Catálogo completo: productos, categorías, proveedores y almacenes, archivado, ETag, paginación y filtros | Endpoints CRUD probados y documentados |
| H6 | F6 | Salidas, ajustes, transferencias y reversiones transaccionales | Prueba de concurrencia: 20 salidas sobre stock 10 → 10 éxitos y 10 `409` (`v0.5.0`) |
| H7 | F7 | Historial con paginación por cursor, stock bajo, reportes, exportación CSV segura, auditoría y reconciliación | API funcional completa |
| H8 | F8 | Rate limiting, encabezados de seguridad, CORS, escaneo de dependencias y secretos, CodeQL, prueba de carga básica | Informe de seguridad y rendimiento |
| H9 | F9 | Dockerfile, despliegue a staging, Key Vault, migraciones en el pipeline, observabilidad | Aplicación accesible con smoke tests |
| H10 | F10 | README con diagramas, datos de demostración, prueba de restauración de backup y revisión comercial | MVP demostrable (`v1.0.0`) |

## 16. Definition of Done

Una historia se considera terminada cuando:
- Cumple los criterios de aceptación.
- Las reglas de negocio están cubiertas por pruebas.
- Se verificó autorización y tenant scope.
- Maneja errores de forma consistente.
- No filtra datos sensibles en logs.
- Está documentada si modifica el contrato de API.
- No rompe build, pruebas ni análisis estático.
- Incluye migración reversible o plan de compatibilidad cuando cambia el esquema.
- Su PR enlaza el issue, pasa el CI y fue revisado antes del merge.

## 17. Registro de decisiones arquitectónicas (ADR)

Crear un archivo por decisión en `docs/architecture/decisions/`, cada uno en su propio PR. Plantilla:

```text
# ADR-0001: Título

- Estado: Propuesta | Aceptada | Reemplazada
- Fecha:
- Contexto:
- Decisión:
- Alternativas consideradas:
- Consecuencias positivas:
- Consecuencias negativas/riesgos:
- Cómo se validará:
```

### Decisiones iniciales sugeridas

Una decisión solo pasa a *Aceptada* cuando el responsable del proyecto la aprueba explícitamente.

| ADR | Decisión | Justificación | Revisar si… |
|---|---|---|---|
| ADR-001 | .NET 10 LTS | Soporte de largo plazo y ecosistema .NET actual | La política de soporte cambia. |
| ADR-002 | PostgreSQL | Base relacional transaccional y portable | Una necesidad concreta exige otro motor. |
| ADR-003 | Monolito modular | Menor complejidad de despliegue inicial | Módulos requieren escalado/despliegue independiente. |
| ADR-004 | Clean Architecture pragmática | Separar reglas de negocio de infraestructura | La abstracción agrega más complejidad que valor. |
| ADR-005 | Multi-tenancy lógico | Menor costo operacional inicial | Requisitos de aislamiento contractual/regulatorio demanden DB separada. |
| ADR-006 | Movimientos inmutables | Auditoría y trazabilidad | No debería cambiar; ampliar con correcciones compensatorias. |
| ADR-007 | Docker + CI/CD | Reproducibilidad y calidad | No debería cambiar; puede variar proveedor. |
| ADR-008 | EF Core | Productividad e integración con .NET | Consultas críticas requieran SQL especializado. |
| ADR-009 | Estrategia de concurrencia del saldo: UPDATE condicional atómico (**Aceptada**, ver [ADR-0009](architecture/decisions/0009-concurrencia-del-saldo.md)) | Evita sobreventa sin reintentos y es verificable con una prueba | La contención real exija otro enfoque. |
| ADR-010 | Identidad: ASP.NET Core Identity + JWT detrás de una abstracción (**Aceptada**, ver [ADR-0010](architecture/decisions/0010-identidad-y-autenticacion.md)) | Menor costo inicial con posibilidad de migrar a OIDC | Se necesite SSO/MFA administrado. |
| ADR-011 | Tipo de cantidades: `decimal(18,3)` con unidad de medida que define si admite fracciones (**Aceptada**, ver [ADR-0011](architecture/decisions/0011-tipo-de-cantidades.md)) | Cubre unidades fraccionarias y enteras | Todas las unidades sean indivisibles. |
| ADR-012 | Controllers para definir los endpoints (**Aceptada**, ver [ADR-0012](architecture/decisions/0012-controllers-vs-minimal-apis.md)) | Familiaridad del mercado frente a menor ceremonia | Cambien el equipo o los requisitos. |

## 18. Riesgos y mitigaciones

| Riesgo | Mitigación |
|---|---|
| Fuga de datos entre tenants | Tenant scope centralizado, claves foráneas compuestas, restricciones y pruebas negativas. |
| Saldo incorrecto por concurrencia | Operación atómica, transacciones y pruebas concurrentes. |
| Movimientos duplicados por reintentos | Idempotency-Key obligatorio y pruebas de repetición. |
| Complejidad arquitectónica prematura | Monolito modular y abstracciones justificadas. |
| Costos cloud inesperados | Presupuesto, alertas y revisión mensual. |
| Dependencia de proveedor | Adaptadores y evitar acoplar Domain a servicios cloud. |
| Backups inutilizables | Ensayar restauraciones periódicamente. |
| API incompatible | Versionado y pruebas de contrato. |
| Exposición de secretos | Secret manager, rotación, secret scanning y push protection. |
| Dependencias con licencia o vulnerabilidades | Revisión de licencias, Dependabot y análisis en CI. |
| Inyección de fórmulas en CSV | Neutralización de celdas en la exportación. |
| Abuso de login o registro | Rate limiting y bloqueo de cuentas. |

## 19. Checklist de inicio

- [ ] Configurar el repositorio en GitHub (protección de `main`, milestones, labels, Project, plantillas).
- [ ] Crear repositorio y solución .NET.
- [ ] Instalar SDK y fijar versión con `global.json`.
- [ ] Definir convenciones de nombres y formato (`.editorconfig`).
- [ ] Crear proyectos Domain, Application, Infrastructure y API.
- [ ] Crear proyectos de pruebas.
- [ ] Configurar PostgreSQL local con Docker Compose.
- [ ] Configurar CI para build y tests.
- [ ] Escribir primeros ADR.
- [ ] Modelar Tenant, Product, Warehouse, InventoryBalance y InventoryMovement, todos con `TenantId`.
- [ ] Implementar primero una operación vertical completa: registrar entrada y consultar saldo.

---

## Referencias oficiales

- [.NET](https://learn.microsoft.com/dotnet/)
- [ASP.NET Core](https://learn.microsoft.com/aspnet/core/)
- [Entity Framework Core](https://learn.microsoft.com/ef/core/)
- [PostgreSQL Documentation](https://www.postgresql.org/docs/)
- [Docker Documentation](https://docs.docker.com/)
- [Azure Architecture Center](https://learn.microsoft.com/azure/architecture/)
- [OpenAPI Specification](https://spec.openapis.org/oas/latest.html)
- [OWASP Application Security Verification Standard](https://owasp.org/www-project-application-security-verification-standard/)
- [Conventional Commits](https://www.conventionalcommits.org/)

**Regla de mantenimiento:** actualizar este documento cuando cambie el alcance o una decisión técnica. Registrar el motivo, las alternativas y las consecuencias; no modificar la arquitectura solo porque una tecnología esté de moda.
