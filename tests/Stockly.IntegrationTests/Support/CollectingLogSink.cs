using System.Collections.Concurrent;
using Serilog.Core;
using Serilog.Events;

namespace Stockly.IntegrationTests.Support;

/// <summary>Guarda en memoria los eventos de log para poder inspeccionarlos en las pruebas.</summary>
public sealed class CollectingLogSink : ILogEventSink
{
    private readonly ConcurrentQueue<LogEvent> _events = new();

    public IReadOnlyCollection<LogEvent> Events => [.. _events];

    public void Emit(LogEvent logEvent) => _events.Enqueue(logEvent);
}
