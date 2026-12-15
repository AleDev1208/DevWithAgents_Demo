using System.Net;
using System.Text.Json;
using Stockly.IntegrationTests.Support;

namespace Stockly.IntegrationTests;

public sealed class ApiBaseTests : IDisposable
{
    private const string CorrelationHeader = "X-Correlation-ID";

    private readonly StocklyApiFactory _factory = new();
    private readonly HttpClient _client;

    public ApiBaseTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_endpoints_respond_ok_without_authentication(string path)
    {
        var response = await _client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Response_includes_a_generated_correlation_id_when_none_is_sent()
    {
        var response = await _client.GetAsync("/health/live", TestContext.Current.CancellationToken);

        Assert.True(response.Headers.TryGetValues(CorrelationHeader, out var values));
        Assert.False(string.IsNullOrWhiteSpace(values.Single()));
    }

    [Fact]
    public async Task Valid_incoming_correlation_id_is_reused()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add(CorrelationHeader, "mi-id-123");

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal("mi-id-123", response.Headers.GetValues(CorrelationHeader).Single());
    }

    [Theory]
    [InlineData("id con espacios")]
    [InlineData("<script>alert(1)</script>")]
    public async Task Unsafe_incoming_correlation_id_is_replaced(string unsafeValue)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.TryAddWithoutValidation(CorrelationHeader, unsafeValue);

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.NotEqual(unsafeValue, response.Headers.GetValues(CorrelationHeader).Single());
    }

    [Fact]
    public async Task Too_long_incoming_correlation_id_is_replaced()
    {
        var tooLong = new string('a', 65);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add(CorrelationHeader, tooLong);

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.NotEqual(tooLong, response.Headers.GetValues(CorrelationHeader).Single());
    }

    [Fact]
    public async Task Request_logs_carry_the_correlation_id()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add(CorrelationHeader, "log-check-1");

        await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Contains(
            _factory.Logs.Events,
            e => e.Properties.TryGetValue("CorrelationId", out var value)
                 && value.ToString() == "\"log-check-1\"");
    }

    [Fact]
    public async Task Unhandled_exception_returns_problem_details_without_leaking_internals_in_production()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/test/throw");
        request.Headers.Add(CorrelationHeader, "error-check-1");

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(body);
        Assert.Equal(500, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("internal.unexpected", json.RootElement.GetProperty("errorCode").GetString());
        Assert.Equal("error-check-1", json.RootElement.GetProperty("correlationId").GetString());

        Assert.DoesNotContain(ThrowingController.SecretMessage, body, StringComparison.Ordinal);
        Assert.DoesNotContain("InvalidOperationException", body, StringComparison.Ordinal);
        Assert.DoesNotContain("   at ", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unhandled_exception_is_logged_as_an_error()
    {
        await _client.GetAsync("/test/throw", TestContext.Current.CancellationToken);

        Assert.Contains(
            _factory.Logs.Events,
            e => e.Level == Serilog.Events.LogEventLevel.Error && e.Exception is InvalidOperationException);
    }
}
