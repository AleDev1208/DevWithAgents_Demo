# Threat model inicial (STRIDE)

- **Estado:** Versión 0.1, previa a la implementación
- **Fecha:** 2026-12-12
- **Relacionado:** [ADR-0005](../architecture/decisions/0005-multi-tenancy-logico.md), [ADR-0009](../architecture/decisions/0009-concurrencia-del-saldo.md), [ADR-0010](../architecture/decisions/0010-identidad-y-autenticacion.md), RNF-01, RNF-02

Este modelo de amenazas es ligero y se revisa en cada fase. Se centra en lo que más daño causaría a un SaaS de inventario multiempresa: **que una empresa vea o modifique datos de otra** y **que un usuario obtenga más permisos de los que tiene**.

## 1. Qué protegemos

| Activo | Por qué importa |
|---|---|
| Datos de cada tenant (productos, saldos, movimientos, proveedores) | Información comercial confidencial. |
| Integridad de saldos y movimientos | Si es incorrecta, el producto pierde su razón de ser. |
| Credenciales, access tokens y refresh tokens | Dan acceso a un tenant. |
| Claves de firma y secretos | Permiten falsificar identidades. |
| Auditoría | Evidencia de quién hizo qué. |

## 2. Flujo de datos y fronteras de confianza

```mermaid
flowchart LR
    U["Cliente (navegador o app)"] -->|"HTTPS, frontera 1"| API["API ASP.NET Core"]
    API -->|"frontera 2"| DB[("PostgreSQL compartida")]
    API -->|"frontera 3"| SEC["Gestor de secretos"]
    API -->|"frontera 4"| MAIL["Servicio de email"]
    CI["CI/CD y repositorio"] -->|"despliegue"| API
```

- **Frontera 1:** todo lo que llega del cliente es **no confiable**, incluidos el cuerpo, los encabezados, los parámetros y cualquier `TenantId` enviado.
- **Frontera 2:** la base de datos aloja a todos los tenants; el aislamiento depende del código y de las restricciones.
- **Frontera 3 y 4:** servicios externos; se aíslan tras adaptadores.

## 3. Amenazas, mitigaciones y verificación

**Estado:** `Definida` = acordada en un ADR o en el roadmap; `Pendiente` = falta diseñarla; `Aceptada` = riesgo asumido de forma explícita. Ninguna está implementada todavía.

| ID | STRIDE | Amenaza | Mitigación | Cómo se verifica | Fase | Estado |
|---|---|---|---|---|---|---|
| T-01 | Spoofing | Fuerza bruta o relleno de credenciales en el login | Bloqueo de cuenta, política de contraseñas, rate limiting estricto, mensajes de error genéricos | Pruebas de integración de bloqueo y de límite de peticiones | F4, F8 | Definida |
| T-02 | Spoofing | Token JWT falsificado o alterado | Validación de firma, algoritmo esperado, emisor, audiencia y expiración; clave fuera del repositorio | Pruebas con token alterado, expirado y con algoritmo inesperado | F4 | Definida |
| T-03 | Spoofing | Robo de refresh token | Guardado como hash, rotación en cada uso, detección de reutilización que revoca la cadena | Prueba de reutilización de refresh token | F4 | Definida |
| T-04 | Spoofing | Enumeración de usuarios o invitaciones mediante diferencias en las respuestas | Mensajes genéricos en login, registro e invitaciones; tokens de invitación de un solo uso, con expiración y guardados como hash | Pruebas de respuestas indistinguibles | F4 | Definida |
| T-05 | Tampering | Cliente envía un `TenantId` ajeno en el cuerpo o encabezado | El tenant se toma solo del claim del token validado; los DTO de entrada no incluyen `TenantId` | Prueba que envía un `TenantId` distinto y comprueba que se ignora | F2, F4 | Definida |
| T-06 | Tampering | Saldo incorrecto o negativo por solicitudes concurrentes | UPDATE condicional atómico y `CHECK (quantity >= 0)` (ADR-0009) | Prueba de 20 salidas concurrentes sobre stock 10 | F6 | Definida |
| T-07 | Tampering | Reintento de red duplica un movimiento | `Idempotency-Key` obligatoria con clave única por `(TenantId, Key)`; misma clave con cuerpo distinto se rechaza | Prueba de doble envío y de misma clave con cuerpo distinto | F3, F6 | Definida |
| T-08 | Tampering | Edición o borrado de movimientos históricos | Movimientos inmutables sin operaciones de actualización ni borrado; correcciones por reversión (ADR-0006) | Prueba de arquitectura y de API sobre operaciones inexistentes | F3, F6 | Definida |
| T-09 | Repudiation | Una acción no se puede atribuir a nadie | Auditoría con actor, fecha, operación y entidad; correlation ID en logs | Prueba de que cada comando deja su `AuditEntry` | F7 | Definida |
| T-10 | Info. disclosure | **Un tenant lee o modifica recursos de otro** (acceso por ID) | Filtros globales de EF Core, interceptor de `SaveChanges`, claves foráneas compuestas con `TenantId`; recurso ajeno responde `404` (ADR-0005) | Suite de pruebas de aislamiento entre tenants, lectura y escritura | F2, F4 | Definida |
| T-11 | Info. disclosure | Una consulta con `ExecuteUpdate` o SQL explícito olvida el filtro de tenant | `tenant_id` escrito explícitamente en el `WHERE`; revisión obligatoria en cada PR que use SQL directo (ADR-0009) | Prueba de aislamiento específica para cada operación con SQL directo | F3, F6 | Definida |
| T-12 | Info. disclosure | Secretos, contraseñas o tokens aparecen en logs o respuestas | No registrar credenciales ni tokens; errores sin stack traces en producción | Prueba de logs y revisión de `ProblemDetails` | F4, F8 | Definida |
| T-13 | Info. disclosure | Secretos subidos al repositorio | `.env` fuera de Git, secret scanning y push protection, gestor de secretos | Escaneo en CI y revisión del diff | F1, F8 | Definida |
| T-14 | Info. disclosure | Copias de seguridad contienen datos de todos los tenants | Acceso restringido y cifrado de backups; prueba de restauración | Revisión operativa y restauración probada | F9, F10 | Pendiente |
| T-15 | Denial of service | Abuso de endpoints costosos (login, exportación, búsquedas) | Rate limiting por tenant, paginación limitada, tamaño máximo de petición, orden solo por campos permitidos | Pruebas de límites y prueba de carga básica | F7, F8 | Definida |
| T-16 | Elevation of privilege | Un rol bajo ejecuta operaciones de otro superior | Autorización por políticas en cada endpoint; comprobación de rol | Matriz de pruebas rol × endpoint | F4 | Definida |
| T-17 | Elevation of privilege | Un usuario se asigna o asigna a otro un rol superior al suyo, o se deja el tenant sin propietario | Solo el propietario gestiona roles; no se puede conceder un rol mayor al propio ni eliminar al último propietario | Pruebas de cambio de rol y de desactivación del último propietario | F4 | Definida |
| T-18 | Elevation of privilege | El administrador de plataforma accede sin control a datos de negocio | Acceso auditado y limitado; diseño exacto por definir | — | F4 o posterior | Pendiente |
| T-19 | Tampering | Inyección de fórmulas en un CSV exportado (`=`, `+`, `-`, `@`) | Neutralizar las celdas peligrosas al exportar (RNF-15) | Prueba de exportación con valores maliciosos | F7 | Definida |
| T-20 | Tampering | Dependencia vulnerable o comprometida | Dependabot, análisis de dependencias vulnerables y CodeQL en CI; revisión de licencias | Resultado del pipeline de CI | F1, F8 | Definida |
| T-21 | Spoofing | Un access token sigue siendo válido tras desactivar al usuario o cambiar su rol | Vida corta del token y revocación inmediata de los refresh tokens | Prueba de que el refresh falla tras desactivar al usuario | F4 | Aceptada |

## 4. Riesgos aceptados y pendientes

- **T-21 (aceptado):** durante la vida del access token, un usuario desactivado conserva el acceso. Si no es tolerable, se añadirá una comprobación del estado del usuario en cada petición (ver ADR-0010).
- **T-18 (pendiente):** hay que definir qué puede hacer el administrador de plataforma y cómo se audita antes de implementar ese rol.
- **T-14 (pendiente):** el cifrado y el control de acceso de los backups dependen del proveedor elegido en F9.
- **Fuera de alcance por ahora:** ataques a la infraestructura del proveedor cloud, ingeniería social y seguridad física.
- **Supuesto:** la base de datos compartida es un único punto de fallo del aislamiento. Row-Level Security de PostgreSQL se evaluará como defensa adicional en F8.

## 5. Mantenimiento

Revisar este documento al terminar cada fase y cuando cambie la arquitectura, el modelo de identidad o la superficie de la API. Cada amenaza debe enlazar su prueba cuando esta exista. Una amenaza no se da por mitigada hasta que la prueba que la verifica pase en el CI.
