using System.Text.Json;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Sending a list row's button (Stage 6.3).</summary>
public class RuntimeItemActionsTests
{
    [Fact]
    public async Task Sends_the_rows_request_to_the_product_api()
    {
        var api = new FakeApi();
        var error = await new RuntimeItemActions(api).RunAsync(new HiggsItemAction
            { Method = "PATCH", Url = "/api/product/partnertask/5/status", BodyJson = """{"status":"Completed"}""" });

        Assert.Null(error);
        Assert.Equal(("PATCH", "api/product/partnertask/5/status", """{"status":"Completed"}"""), (api.Method, api.Path, api.Body));
    }

    [Fact]
    public async Task A_failure_comes_back_as_a_message_and_other_hosts_are_never_called()
    {
        var api = new FakeApi { Status = ProductApiStatus.Failed };
        Assert.NotNull(await new RuntimeItemActions(api).RunAsync(new HiggsItemAction { Method = "POST", Url = "/api/product/x" }));

        var other = new FakeApi();
        Assert.NotNull(await new RuntimeItemActions(other).RunAsync(new HiggsItemAction { Method = "POST", Url = "https://elsewhere.example/x" }));
        Assert.Null(other.Path);
    }

    private sealed class FakeApi : IProductApiClient
    {
        public ProductApiStatus Status = ProductApiStatus.Ok;
        public string? Method, Path, Body;
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default)
        {
            (Method, Path, Body) = (method.Method, path, body == null ? null : JsonSerializer.Serialize(body));
            return Task.FromResult(new ProductApiResult<TResponse>(Status));
        }
    }
}
