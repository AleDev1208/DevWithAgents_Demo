using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Stockly.Api.Middleware;

namespace Stockly.Api.Errors;

/// <summary>
/// Convierte cualquier excepción no controlada en una respuesta <c>ProblemDetails</c> 500
/// con un código de error estable. Nunca expone la excepción fuera de Development.
/// </summary>
public sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public const string UnexpectedErrorCode = "internal.unexpected";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        LogUnhandledException(logger, exception);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Ocurrió un error inesperado.",
            Type = "https://httpstatuses.com/500",
            Instance = httpContext.Request.Path,
            Detail = environment.IsDevelopment() ? exception.ToString() : null,
        };
        problem.Extensions["errorCode"] = UnexpectedErrorCode;

        if (httpContext.Items[CorrelationIdMiddleware.ItemKey] is string correlationId)
        {
            problem.Extensions["correlationId"] = correlationId;
        }

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Excepción no controlada")]
    private static partial void LogUnhandledException(ILogger logger, Exception exception);
}
