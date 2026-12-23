using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Product;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Onboarding from metadata (Stage 7.7): the v5 pages' save configs, run end to end against fakes.</summary>
public class RuntimeOnboardingTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name)), Json)!;

    private sealed class FakePlatformApi : IRuntimePlatformApi
    {
        public readonly Dictionary<string, string> Replies = new(StringComparer.OrdinalIgnoreCase);
        public readonly List<(string Path, string Body)> Sent = new();
        public Task<ProductApiResult<JsonElement>> SendAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken = default)
        {
            Sent.Add((path, JsonSerializer.Serialize(body, Json)));
            return Task.FromResult(Replies.TryGetValue(path, out var r)
                ? new ProductApiResult<JsonElement>(ProductApiStatus.Ok, JsonDocument.Parse(r).RootElement.Clone(), 200)
                : new ProductApiResult<JsonElement>(ProductApiStatus.Failed, default, 400, new ApiProblem("Bad Request", "The code is wrong.", 400)));
        }
    }

    private sealed class FakeSignIn : IRuntimeSignIn
    {
        public (string Token, string? Refresh, string? Phone)? Last;
        public bool Works = true;
        public Task<bool> SignInAsync(string token, string? refreshToken, string? phoneNumber)
        {
            Last = (token, refreshToken, phoneNumber);
            return Task.FromResult(Works);
        }
    }

    private sealed class FakeRuntime : IRuntimeSession
    {
        public RuntimeView? View;
        public int Resets;
        public RuntimeSessionStatus StatusOf(string platform) => RuntimeSessionStatus.Ready;
        public RuntimeLoadError? ErrorOf(string platform) => null;
        public RuntimeView? ViewOf(string platform) => View;
        public Task<RuntimeView?> EnsureLoadedAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult(View);
        public void Reset() => Resets++;
        public Task<RuntimeSnapshotChange?> CheckForUpdateAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult<RuntimeSnapshotChange?>(null);
        public event Action? Changed { add { } remove { } }
        public event Action<RuntimeSnapshotChange>? SnapshotChanged { add { } remove { } }
    }

    private sealed class FakeProduct : IProductContext
    {
        public int OrganizationId => 1;
        public int ProductId => 4;
        public string ProductCode => "KONNET";
        public string ProductName => "Konnet";
        public bool IsAvailable => true;
        public ProductContextSource Source => default;
    }

    // The v5 onboarding page from the public snapshot, carrying its saveConfigJson and workflowJson.
    private static (HiggsDynamicPageModel Page, RuntimeSavePlan Plan) OnboardingPage(string route, string value, string save, string flow)
    {
        var snapshot = Read<ApplicationContextSnapshotDto>("snapshot.public.org1.json");
        var (feature, page) = snapshot.Features.SelectMany(f => f.Pages.Select(p => (f, p))).First(x => x.p.Route == route);
        page.SaveConfigJson = save;
        page.WorkflowJson = flow;
        var model = RuntimePageBuilder.Build(new RuntimePageRef(feature, page), "5", "Mobile");
        model.EditableFields.Single().Value = value;
        return (model, RuntimeSavePlan.For(page)!);
    }

    // The configs in docs/konnet/v5/01-konnet-v5-metadata.sql (the SQL's '' is one quote).
    private const string MobileSave = """{"mode":"external","api":"platform","url":"/api/platform/onboarding/otp/send","httpMethod":"POST","payloadSource":"page","payloadMap":{"phoneNumber":"PhoneNumber"}}""";
    private const string MobileFlow = """{"stage":"onboarding","events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"setValue","target":"Session.PhoneNumber","value":"{{Fields.PhoneNumber}}"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/otp"}]}""";
    private const string OtpSave = """{"mode":"external","api":"platform","url":"/api/platform/onboarding/otp/verify","httpMethod":"POST","payloadSource":"page","payloadMap":{"phoneNumber":"{{Session.PhoneNumber}}","code":"Code","productId":"{{Product.ProductId}}","roleKey":"{{Session.RoleKey}}"}}""";
    private const string OtpFlow = """{"stage":"onboarding","events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"setValue","target":"Session.Token","value":"{{Result.token}}"},{"action":"setValue","target":"Session.RefreshToken","value":"{{Result.refreshToken}}"},{"action":"reloadRuntimeContext"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"{{Result.isNewUser}} == true && {{Result.roleKey}} == 'FieldPartner'","route":"onboarding/profile"},{"when":"true","route":"{{Runtime.landingRoute}}"}]}""";

    private static RuntimeTemplateValues Values() => RuntimeTemplateValues.For("/app/onboarding/x", null, DateTimeOffset.UtcNow) with { Platform = "Mobile" };

    [Fact]
    public async Task The_mobile_step_sends_the_number_keeps_it_and_moves_to_the_otp_page()
    {
        var api = new FakePlatformApi { Replies = { ["/api/platform/onboarding/otp/send"] = """{"sent":true}""" } };
        var session = new RuntimeSessionValues();
        var (page, plan) = OnboardingPage("onboarding/mobile", "9990000001", MobileSave, MobileFlow);

        var outcome = await new RuntimePageSaver(new ThrowingProductApi(), new FakeProduct(), session, api).SaveAsync(page, plan, Values());

        Assert.True(outcome.Saved);
        var (path, body) = Assert.Single(api.Sent);
        Assert.Equal("/api/platform/onboarding/otp/send", path);
        Assert.Equal("""{"phoneNumber":"9990000001"}""", body);
        Assert.Equal("9990000001", session.All["PhoneNumber"]);
        Assert.Equal("onboarding/otp", outcome.NavigateTo);
    }

    [Theory]
    [InlineData("""{"token":"t1","refreshToken":"r1","isNewUser":true,"roleKey":"FieldPartner"}""", "onboarding/profile")]
    [InlineData("""{"token":"t1","refreshToken":"r1","isNewUser":false,"roleKey":"FieldPartner"}""", "home/field-partner")]
    public async Task The_otp_step_signs_in_reloads_the_app_and_routes_new_and_returning_users(string reply, string route)
    {
        var api = new FakePlatformApi { Replies = { ["/api/platform/onboarding/otp/verify"] = reply } };
        var session = new RuntimeSessionValues();
        session.Set("PhoneNumber", "9990000001");
        session.Set("RoleKey", "FieldPartner");
        var signIn = new FakeSignIn();
        var runtime = new FakeRuntime { View = new RuntimeView("Mobile", Read<ApplicationRuntimeContextDto>("context.field-partner.mobile.json"), Read<ApplicationContextSnapshotDto>("snapshot.org1.json")) };
        var (page, plan) = OnboardingPage("onboarding/otp", "123456", OtpSave, OtpFlow);

        var outcome = await new RuntimePageSaver(new ThrowingProductApi(), new FakeProduct(), session, api, signIn, runtime).SaveAsync(page, plan, Values());

        using var body = JsonDocument.Parse(api.Sent.Single().Body);
        Assert.Equal("9990000001", body.RootElement.GetProperty("phoneNumber").GetString());
        Assert.Equal("123456", body.RootElement.GetProperty("code").GetString());
        Assert.Equal(4, body.RootElement.GetProperty("productId").GetInt32());
        Assert.Equal("FieldPartner", body.RootElement.GetProperty("roleKey").GetString());

        Assert.Equal(("t1", "r1", "9990000001"), signIn.Last);
        Assert.False(session.All.ContainsKey("Token"));            // tokens aren't kept in flow values
        Assert.False(session.All.ContainsKey("RefreshToken"));
        Assert.Equal(1, runtime.Resets);
        Assert.Empty(outcome.Remaining);
        Assert.Equal(route, outcome.NavigateTo);
    }

    [Fact]
    public async Task A_wrong_code_stays_on_the_page_and_says_why()
    {
        var api = new FakePlatformApi();
        var signIn = new FakeSignIn();
        var (page, plan) = OnboardingPage("onboarding/otp", "000000", OtpSave, OtpFlow);
        var outcome = await new RuntimePageSaver(new ThrowingProductApi(), new FakeProduct(), new RuntimeSessionValues(), api, signIn, new FakeRuntime()).SaveAsync(page, plan, Values());
        Assert.False(outcome.Saved);
        Assert.Equal("The code is wrong.", outcome.Notice);
        Assert.Null(outcome.NavigateTo);
        Assert.Null(signIn.Last);
    }

    [Fact]
    public async Task If_signing_in_fails_the_user_is_told_and_stays()
    {
        var api = new FakePlatformApi { Replies = { ["/api/platform/onboarding/otp/verify"] = """{"token":"t1","refreshToken":"r1"}""" } };
        var (page, plan) = OnboardingPage("onboarding/otp", "123456", OtpSave, OtpFlow);
        var outcome = await new RuntimePageSaver(new ThrowingProductApi(), new FakeProduct(), new RuntimeSessionValues(), api, new FakeSignIn { Works = false }, new FakeRuntime())
            .SaveAsync(page, plan, Values());
        Assert.StartsWith("You're verified, but we couldn't sign you in", outcome.Notice);
        Assert.Null(outcome.NavigateTo);
    }

    [Theory]
    [InlineData("/api/platform/onboarding/otp/send", true)]
    [InlineData("api/platform/onboarding/otp/verify", true)]
    [InlineData("/api/product/partnertask", false)]
    [InlineData("/api/platform/../admin", false)]
    [InlineData("https://elsewhere.example/api/platform/x", false)]
    public void Platform_saves_only_reach_platform_paths(string path, bool allowed) => Assert.Equal(allowed, RuntimePlatformApi.IsAllowed(path));

    // Onboarding never calls the Product API.
    private sealed class ThrowingProductApi : IProductApiClient
    {
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default) => throw new InvalidOperationException(path);
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default) => throw new InvalidOperationException(path);
        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default) => throw new InvalidOperationException(path);
    }
}
