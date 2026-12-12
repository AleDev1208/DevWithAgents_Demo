# ADR-0010: Identidad y autenticación

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

La API necesita autenticar usuarios, asociarlos a una empresa (tenant) y propagar esa información de forma que no pueda falsificarse. El tenant es la base del aislamiento de datos (ADR-0005), por lo que un error de identidad es un error de seguridad crítico.

Requisitos relacionados: RF-01, RF-02, RF-03, RF-20, RF-21, RNF-01, RNF-02, RNF-13 y RNF-14. El roadmap indica además no implementar criptografía ni gestión de contraseñas manualmente.

Restricciones del MVP: sin costo adicional, funcionando con `docker compose up`, y con un usuario perteneciente a un único tenant (el modelo `TenantMembership` ya admite varios para el futuro).

## Decisión

Usar **ASP.NET Core Identity** para la gestión de usuarios y credenciales, y emitir desde la propia API un **JWT de acceso de vida corta** junto con un **refresh token rotativo**. Todo queda detrás de una interfaz `IIdentityService` definida en Application e implementada en Infrastructure; ni Domain ni Application dependen de tipos de ASP.NET Core Identity.

### Credenciales

- El hash de contraseñas lo realiza el `PasswordHasher` de ASP.NET Core Identity; no se implementa criptografía propia.
- Política de contraseñas, bloqueo tras intentos fallidos y confirmación de email activados.
- Los errores de login no revelan si el usuario existe (mensaje genérico).
- Rate limiting estricto en login, registro y refresh (RNF-13).

### Access token (JWT)

- Vida corta (del orden de minutos; el valor exacto es configurable y se fija al implementar).
- Claims mínimos: identificador del usuario (`sub`), `tenant_id`, rol y `jti`. No contiene datos sensibles.
- Firma con una clave que **no está en el repositorio** (gestor de secretos). El algoritmo concreto (simétrico o asimétrico con `kid` para rotación) se fija durante la implementación y se documenta.
- La API valida firma, algoritmo esperado, emisor, audiencia y expiración. El `tenant_id` se toma **únicamente** del token validado (ADR-0005).

### Refresh token

- Valor aleatorio criptográficamente seguro, entregado una sola vez al cliente.
- En la base de datos se guarda **solo su hash**, nunca el valor.
- **Rotación en cada uso:** al refrescar se invalida el token anterior y se entrega uno nuevo.
- **Detección de reutilización:** si se presenta un refresh token ya usado, se revoca toda su cadena de sesión.
- Se revocan los refresh tokens al desactivar al usuario, cambiar su contraseña o cerrar sesión.
- Expiración configurable.

### Alta e invitaciones

- RF-20 (alta de empresa) crea el usuario propietario y su tenant en una sola operación atómica.
- RF-21 (invitaciones) usa tokens de un solo uso con expiración, también almacenados como hash.

## Alternativas consideradas

- **Proveedor OIDC externo (Keycloak, Auth0, Entra External ID):** delega MFA, SSO y recuperación de cuenta y reduce el código de seguridad propio. Se descarta para el MVP porque complica el alta de empresas y las invitaciones (hay que sincronizar con el proveedor), añade dependencia, costos y configuración, y no funciona tan simple con un entorno local autocontenido. La abstracción `IIdentityService` permite migrar más adelante.
- **OpenIddict (servidor OIDC dentro de la API):** basado en estándares y sin costo, pero con curva de aprendizaje alta, más configuración y más superficie de seguridad por mantener, sin necesidad concreta en el MVP.
- **Endpoints de identidad incluidos en ASP.NET Core (`MapIdentityApi`):** pensados para escenarios simples. A confirmar durante la implementación si cubren claims de tenant, detección de reutilización del refresh token e invitaciones; si no, se descartan.

## Consecuencias positivas

- Sin costo ni dependencia externa; funciona con `docker compose up`.
- Control total del flujo de alta de empresa e invitaciones.
- Stack habitual en proyectos .NET, útil para el portafolio.
- La abstracción permite sustituir el proveedor sin tocar el dominio.

## Consecuencias negativas y riesgos

- **Se emiten tokens propios:** la firma, la rotación de claves y la revocación son responsabilidad del proyecto. Un error aquí es un error de seguridad.
- **Revocación diferida:** un access token ya emitido sigue siendo válido hasta que expira, aunque se desactive al usuario o cambie su rol. La vida corta limita la ventana. Si no es aceptable, se añadirá una verificación del estado del usuario en cada petición o una lista de revocación.
- MFA, SSO y recuperación de cuenta avanzada no están en el MVP y habría que construirlos o migrar a un proveedor administrado.
- Hay que cuidar que los refresh tokens, hashes y tokens no aparezcan en logs.

## Cómo se validará

- Pruebas de integración de autenticación:
  - credenciales inválidas, cuenta bloqueada y email sin confirmar no obtienen sesión;
  - un token expirado, con firma alterada o con algoritmo inesperado es rechazado;
  - un `tenant_id` enviado en el cuerpo o en un encabezado no sustituye al del token;
  - reutilizar un refresh token revoca su cadena;
  - un usuario desactivado no puede refrescar su sesión.
- Pruebas de que los logs no contienen contraseñas ni tokens (criterio de salida del MVP).
- Revisión de la configuración de seguridad antes de producción (fase de endurecimiento).
- Revisar esta decisión si se necesita SSO o MFA administrado.
