# API base: salud, errores, correlación y logs

## Endpoints operativos

| Endpoint | Para qué sirve | Respuesta |
|---|---|---|
| `GET /health/live` | **Liveness:** el proceso está vivo y responde. No comprueba dependencias. | `200 Healthy` |
| `GET /health/ready` | **Readiness:** la API puede atender tráfico. Hoy no comprueba nada más; la comprobación de PostgreSQL se añade en F2 con EF Core. | `200 Healthy` |

Ninguno requiere autenticación. No contienen datos de negocio.

## Correlation ID (RNF-06)

- Cada respuesta incluye la cabecera `X-Correlation-ID`.
- Si el cliente envía esa cabecera con un valor válido, se **reutiliza**; si no, se genera uno nuevo.
- Un valor es válido si tiene como máximo 64 caracteres y solo contiene letras ASCII, números, `-`, `_` o `.`. Cualquier otro valor se descarta y se sustituye por uno generado, para evitar inyección de contenido en logs y cabeceras.
- El identificador aparece como propiedad `CorrelationId` en **todos** los logs de la petición y en los errores.

## Errores (RNF-17)

Los errores no controlados devuelven `500` con `application/problem+json`:

```json
{
  "type": "https://httpstatuses.com/500",
  "title": "Ocurrió un error inesperado.",
  "status": 500,
  "instance": "/ruta/solicitada",
  "errorCode": "internal.unexpected",
  "correlationId": "demo-123",
  "traceId": "00-..."
}
```

- `errorCode` es **estable**: los clientes deben basarse en él y no en el texto de `title`.
- Fuera de `Development` la respuesta **nunca** incluye el mensaje, el tipo ni la pila de la excepción. Esa información solo queda en los logs, asociada al `correlationId`.
- En `Development`, el campo `detail` incluye la excepción para facilitar el diagnóstico.

## Logging

- Se usa Serilog sobre `ILogger`; el código de aplicación solo depende de `ILogger`.
- **Development:** texto legible `[hora nivel] [CorrelationId] mensaje`.
- **Resto de entornos:** JSON compacto por línea, apto para herramientas de logs.
- Los niveles se configuran en `appsettings*.json` (sección `Serilog`).
- **No se deben registrar contraseñas, tokens ni datos personales.** Esto se vigilará con pruebas cuando existan esos datos (threat model, T-12).

## Notas

- `UseHttpsRedirection` sigue activo. Sin un puerto HTTPS configurado (por ejemplo, en una ejecución solo HTTP) ASP.NET Core registra un aviso por petición. Se revisará en F8 (HSTS, encabezados) y F9 (TLS terminado en el proveedor).
- Mientras no existan controladores de negocio, ASP.NET Core avisa al arrancar de que no hay acciones registradas. Desaparece con el primer controlador.
