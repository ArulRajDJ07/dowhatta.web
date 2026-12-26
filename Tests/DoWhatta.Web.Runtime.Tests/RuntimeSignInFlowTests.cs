using System.Net;
using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Product;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Sign-in and sign-up fixes from the 26 Dec Konnet test: a wrong code's message, and Back showing the saved choice.</summary>
public class RuntimeSignInFlowTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed class Reply(HttpStatusCode code, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/problem+json") });
    }

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class NoProduct : IProductContext
    {
        public int OrganizationId => 1;
        public int ProductId => 4;
        public string ProductCode => "KONNET";
        public string ProductName => "Konnet";
        public bool IsAvailable => false;
        public ProductContextSource Source => default;
    }

    private static RuntimePlatformApi Api(HttpStatusCode code, string body) => new(
        new Factory(new Reply(code, body)),
        new DoWhatta.Web.Platform.Service.Settings.DoWhattaAPISetting { BaseUrl = "https://platform.example/api/platform/" },
        new NoProduct(), NullLogger<RuntimePlatformApi>.Instance);

    [Fact]
    public async Task A_wrong_code_says_so_instead_of_saying_the_session_ended()
    {
        // The Platform API answers 401 {"detail":"The code is wrong."}; no token was sent, so no session can have ended.
        var result = await Api(HttpStatusCode.Unauthorized, """{"title":"Unauthorized","status":401,"detail":"The code is wrong."}""")
            .SendAsync(HttpMethod.Post, "/api/platform/onboarding/otp/verify", new { code = "000000" });
        Assert.False(result.Succeeded);
        Assert.Equal("The code is wrong.", result.Message);
    }

    [Fact]
    public async Task An_expired_code_and_too_many_tries_use_the_servers_words()
    {
        var result = await Api(HttpStatusCode.Unauthorized, """{"title":"Unauthorized","status":401,"detail":"Too many wrong codes. Ask for a new code."}""")
            .SendAsync(HttpMethod.Post, "/api/platform/onboarding/otp/verify", new { code = "000000" });
        Assert.Equal("Too many wrong codes. Ask for a new code.", result.Message);
    }

    // ---- Back shows the saved choice

    private sealed class Pub(RuntimeView v) : IPublicRuntime
    {
        public Task<RuntimeView?> GetAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult<RuntimeView?>(v);
        public Task<RuntimePageRef?> FindPageAsync(string platform, string? route, CancellationToken cancellationToken = default) => Task.FromResult(v.FindOpenPage(route));
    }

    private sealed class NotSignedIn : IRuntimeSession
    {
        public RuntimeSessionStatus StatusOf(string platform) => RuntimeSessionStatus.Failed;
        public RuntimeLoadError? ErrorOf(string platform) => new(ProductApiStatus.Unauthorized, "Please sign in", 401);
        public RuntimeView? ViewOf(string platform) => null;
        public Task<RuntimeView?> EnsureLoadedAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult<RuntimeView?>(null);
        public void Reset() { }
        public Task<RuntimeSnapshotChange?> CheckForUpdateAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult<RuntimeSnapshotChange?>(null);
        public event Action? Changed { add { } remove { } }
        public event Action<RuntimeSnapshotChange>? SnapshotChanged { add { } remove { } }
    }

    private sealed class NoApi : IProductApiClient
    {
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Going_back_to_a_flow_step_shows_what_was_chosen_there_and_never_a_code()
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.public.org1.json")), Json)!;
        var role = snapshot.Features.SelectMany(f => f.Pages).First(p => p.Route == "onboarding/role");
        role.WorkflowJson = """{"stage":"onboarding","screen":{"kind":"choice","autoSubmit":true,"title":"Choose Your Role"}}""";
        var flow = new RuntimeSessionValues();
        var loader = new RuntimePageLoader(new NoApi(), new NotSignedIn(), new Pub(RuntimeView.ForPublic("Mobile", snapshot)), signIn: null, flow: flow);

        var first = await loader.LoadAsync("onboarding/role", "Mobile", true, "/app/onboarding/role");
        Assert.NotNull(first.Screen);
        Assert.True(string.IsNullOrEmpty(first.Page!.EditableFields.Single().Value));

        flow.Set("RoleKey", "BrandPartner");   // what the step's setValue kept
        var back = await loader.LoadAsync("onboarding/role", "Mobile", true, "/app/onboarding/role");
        Assert.Equal("BrandPartner", back.Page!.EditableFields.Single().Value);
        Assert.False(back.Page.IsDirty);
    }
}
