using System.Net;
using System.Text.Json;
using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Constants;
using Higgs.Blazor.Foundation.Http;
using Higgs.Blazor.Foundation.Http.policies;
using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Foundation.Session.Storage;
using Xunit;

namespace Higgs.Blazor.Tests;

public class HttpTests
{
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<string?> AuthHeaders { get; } = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            AuthHeaders.Add(request.Headers.Authorization?.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") });
        }
    }

    private sealed class FakeContextService(DoWhattaContext ctx) : IDoWhattaContextService
    {
        public bool IsMobile { get; set; }
        public DoWhattaContext Current => ctx;
        public void ClearContext() { }
        public void SetContext(DoWhattaContext context) { }
        public Task InitializeAsync() => Task.CompletedTask;
    }

    private sealed class Factory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    [Fact]
    public async Task Token_is_sent_on_the_request_not_stored_on_the_shared_client()
    {
        var handler = new RecordingHandler();
        var client = new HttpClient(handler);
        var storage = new BrowserStorage(new BlazorWebStorageProvider());
        var ctx = new DoWhattaContext { Token = "abc123", User = new UserModel { Email = "user@example.com" } };
        var sut = new HttpServiceClient(client, storage, new FakeContextService(ctx),
            new TokenService(storage, new Factory(client)), new ApiRetryPolicy());

        var result = await sut.GetAllAsync<string>("https://api.example.test/items");

        Assert.True(result.IsSuccessful);
        Assert.Equal("Bearer abc123", Assert.Single(handler.AuthHeaders));
        Assert.Null(client.DefaultRequestHeaders.Authorization);
    }

    [Fact]
    public async Task RevokeToken_can_be_awaited()
    {
        var storage = new BrowserStorage(new BlazorWebStorageProvider());
        var sut = new TokenService(storage, new Factory(new HttpClient()));

        var task = sut.RevokeToken();

        Assert.NotNull(task);
        await task;
    }

    [Fact]
    public async Task GetRefreshToken_without_a_stored_context_throws_unauthorized_not_null_reference()
    {
        var storage = new BrowserStorage(new BlazorWebStorageProvider());
        var sut = new TokenService(storage, new Factory(new HttpClient()));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => sut.GetRefreshToken());
    }
}
