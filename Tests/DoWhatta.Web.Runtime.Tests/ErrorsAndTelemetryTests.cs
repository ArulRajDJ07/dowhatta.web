using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Settings;
using Higgs.Blazor.Components.Platform.Dynamic;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Task 8.1: error references users can quote, and telemetry that is on only when configured.</summary>
public class ErrorsAndTelemetryTests
{
    private static IConfiguration Config(params (string key, string? value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.key, v.value)))
            .Build();

    [Fact]
    public void An_error_reference_is_eight_easy_to_read_characters()
    {
        for (var i = 0; i < 200; i++)
        {
            var reference = HiggsErrorReference.New();
            Assert.Equal(8, reference.Length);
            Assert.DoesNotContain(reference, c => "01OIL".Contains(c));
            Assert.All(reference, c => Assert.True(char.IsUpper(c) || char.IsDigit(c)));
        }
    }

    [Fact]
    public void Error_references_differ()
    {
        var references = Enumerable.Range(0, 500).Select(_ => HiggsErrorReference.New()).ToHashSet();
        Assert.Equal(500, references.Count);
    }

    [Fact]
    public void Telemetry_is_off_without_a_connection_string()
    {
        Assert.Null(TelemetrySettings.ConnectionString(Config()));
        Assert.Null(TelemetrySettings.ConnectionString(Config((TelemetrySettings.SectionKey, "  "))));
    }

    [Fact]
    public void Telemetry_reads_the_app_setting_first_then_the_azure_variable()
    {
        Assert.Equal("InstrumentationKey=a",
            TelemetrySettings.ConnectionString(Config((TelemetrySettings.EnvironmentKey, "InstrumentationKey=a"))));
        Assert.Equal("InstrumentationKey=b",
            TelemetrySettings.ConnectionString(Config(
                (TelemetrySettings.SectionKey, " InstrumentationKey=b "),
                (TelemetrySettings.EnvironmentKey, "InstrumentationKey=a"))));
    }

    [Fact]
    public async Task Every_product_api_call_carries_a_correlation_id()
    {
        HttpRequestMessage? seen = null;
        var handler = new CorrelationIdHandler { InnerHandler = new CaptureHandler(r => seen = r) };
        using var client = new HttpClient(handler);

        await client.GetAsync("http://localhost/api/product/x");

        Assert.NotNull(seen);
        Assert.True(seen!.Headers.TryGetValues(CorrelationIdHandler.Header, out var values));
        Assert.False(string.IsNullOrWhiteSpace(values.Single()));
    }

    [Fact]
    public async Task A_correlation_id_already_set_is_kept()
    {
        HttpRequestMessage? seen = null;
        var handler = new CorrelationIdHandler { InnerHandler = new CaptureHandler(r => seen = r) };
        using var client = new HttpClient(handler);
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/product/x");
        request.Headers.Add(CorrelationIdHandler.Header, "abc");

        await client.SendAsync(request);

        Assert.Equal("abc", seen!.Headers.GetValues(CorrelationIdHandler.Header).Single());
    }

    private sealed class CaptureHandler(Action<HttpRequestMessage> capture) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            capture(request);
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }
}
