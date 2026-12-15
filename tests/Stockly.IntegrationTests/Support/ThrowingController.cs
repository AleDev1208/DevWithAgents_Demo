using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Mvc;

namespace Stockly.IntegrationTests.Support;

/// <summary>Endpoint solo de pruebas para provocar una excepción no controlada.</summary>
[ApiController]
[Route("test/throw")]
public sealed class ThrowingController : ControllerBase
{
    public const string SecretMessage = "mensaje-interno-que-no-debe-salir";

    [HttpGet]
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Las acciones de un controlador no pueden ser estáticas.")]
    public IActionResult Get() => throw new InvalidOperationException(SecretMessage);
}
