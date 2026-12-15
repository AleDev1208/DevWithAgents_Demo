using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;

namespace Stockly.IntegrationTests.Support;

/// <summary>Arranca la API real en memoria, con un sink de logs y un endpoint que lanza excepciones.</summary>
public sealed class StocklyApiFactory(string environment = "Production") : WebApplicationFactory<Program>
{
    public CollectingLogSink Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<ILogEventSink>(Logs);
            services.AddControllers().AddApplicationPart(typeof(ThrowingController).Assembly);
        });
    }
}
