using System.Diagnostics;
using Serilog.Context;

namespace Stockly.Api.Middleware;

/// <summary>
/// Asigna un identificador de correlación a cada petición: reutiliza el de la cabecera
/// <c>X-Correlation-ID</c> si es válido, o genera uno nuevo. Lo devuelve en la respuesta
/// y lo añade a todos los logs de la petición.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ItemKey = "CorrelationId";
    private const int MaxLength = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context.Request.Headers[HeaderName].ToString());

        context.Items[ItemKey] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        Activity.Current?.SetTag("correlation_id", correlationId);

        using (LogContext.PushProperty(ItemKey, correlationId))
        {
            await next(context);
        }
    }

    /// <summary>
    /// Acepta solo valores cortos con caracteres seguros, para evitar inyección en logs y cabeceras.
    /// </summary>
    internal static string ResolveCorrelationId(string? incoming) =>
        IsValid(incoming) ? incoming! : Guid.NewGuid().ToString("N");

    private static bool IsValid(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > MaxLength)
        {
            return false;
        }

        foreach (var c in value)
        {
            var allowed = char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.';
            if (!allowed)
            {
                return false;
            }
        }

        return true;
    }
}
