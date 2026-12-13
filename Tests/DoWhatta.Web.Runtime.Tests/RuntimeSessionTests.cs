using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Product;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Foundation.Authentication.SignIn;
using Higgs.Blazor.Foundation.Authentication.Token;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Loading once per circuit, sharing the snapshot across circuits, and failures, against a fake Product API.</summary>
public class RuntimeSessionTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    private sealed class FakeApi : IProductApiClient
    {
        public string ContextFile = "context.field-partner.mobile.json";
        public string? SnapshotIdOverride;
        public ProductApiStatus ContextStatus = ProductApiStatus.Ok;
        public readonly List<string> Calls = new();

        public bool IsConfigured => true;
        public string WithProduct(string path) => path;

        public async Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
        {
            lock (Calls) Calls.Add(path.Contains("snapshot") ? "snapshot" : "context");
            await Task.Delay(20, cancellationToken);
            if (path.Contains("context"))
            {
                if (ContextStatus != ProductApiStatus.Ok) return new(ContextStatus);
                var ctx = JsonSerializer.Deserialize<ApplicationRuntimeContextDto>(Fixture(ContextFile), Json)!;
                if (SnapshotIdOverride != null) ctx.SnapshotId = SnapshotIdOverride;
                return new(ProductApiStatus.Ok, (T)(object)ctx);
            }
            var snap = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(Fixture("snapshot.org1.json"), Json)!;
            if (SnapshotIdOverride != null) snap.SnapshotId = SnapshotIdOverride;
            return new(ProductApiStatus.Ok, (T)(object)snap);
        }

        public int PublicCalls;
        public ProductApiStatus PublicStatus = ProductApiStatus.Ok;

        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref PublicCalls);
            if (PublicStatus != ProductApiStatus.Ok) return Task.FromResult(new ProductApiResult<T>(PublicStatus));
            var snap = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(Fixture("snapshot.public.org1.json"), Json)!;
            return Task.FromResult(new ProductApiResult<T>(ProductApiStatus.Ok, (T)(object)snap));
        }

        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class FakeProduct : IProductContext
    {
        public int OrganizationId => 1;
        public int ProductId => 1;
        public string ProductCode => "KonnetIn";
        public string ProductName => "Konnet";
        public ProductContextSource Source => ProductContextSource.Configuration;
        public bool IsAvailable => true;
    }

    private sealed class FakeSignOut : ISignOutService
    {
        public event Func<Task>? SignedOut;
        public async Task SignOutAsync(CancellationToken cancellationToken = default) { if (SignedOut != null) await SignedOut(); }
    }

    private sealed class FakeRefresher : ISessionTokenRefresher
    {
        public event Func<Task>? SessionExpired;
        public Task<bool> RefreshAsync(string? failedToken, bool rejected = true, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public bool IsExpiringSoon(string? token, TimeSpan margin) => false;
        public TimeSpan RefreshMargin => TimeSpan.FromSeconds(60);
        public Task ExpireAsync() => SessionExpired?.Invoke() ?? Task.CompletedTask;
    }

    private sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 12, 13, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static RuntimeSession Session(FakeApi api, IRuntimeSnapshotCache cache, FakeSignOut? signOut = null, FakeRefresher? refresher = null, FakeClock? clock = null)
        => new(api, new FakeProduct(), cache, signOut ?? new FakeSignOut(), refresher ?? new FakeRefresher(), NullLogger<RuntimeSession>.Instance,
            new RuntimeSessionOptions { CheckInterval = TimeSpan.FromSeconds(120) }, clock ?? new FakeClock());

    private static PublicRuntime Public(FakeApi api, PublicSnapshotCache cache, FakeClock clock)
        => new(api, new FakeProduct(), cache, NullLogger<PublicRuntime>.Instance, clock);

    [Fact]
    public async Task Public_view_opens_only_pages_with_no_role()
    {
        var pub = Public(new FakeApi(), new PublicSnapshotCache(), new FakeClock());
        var view = await pub.GetAsync("Mobile");

        Assert.NotNull(view);
        Assert.True(view!.IsPublic);
        Assert.Empty(view.RoleKeys);
        Assert.Equal("onboarding/role", view.LandingRoute);
        Assert.NotNull(await pub.FindPageAsync("Mobile", "/onboarding/otp"));
        Assert.Null(await pub.FindPageAsync("Mobile", "home/field-partner"));
        Assert.Contains(view.Snapshot.Roles, r => r.RoleKey == "FieldPartner"); // for a role picker
    }

    [Fact]
    public async Task Public_snapshot_is_cached_for_its_lifetime()
    {
        var api = new FakeApi();
        var clock = new FakeClock();
        var cache = new PublicSnapshotCache { Lifetime = TimeSpan.FromMinutes(5) };

        await Public(api, cache, clock).GetAsync("Mobile");
        await Public(api, cache, clock).GetAsync("Mobile"); // another visitor
        Assert.Equal(1, api.PublicCalls);

        clock.Now += TimeSpan.FromMinutes(6);
        await Public(api, cache, clock).GetAsync("Mobile");
        Assert.Equal(2, api.PublicCalls);
    }

    [Fact]
    public async Task Public_view_keeps_a_stale_copy_when_the_api_fails()
    {
        var api = new FakeApi();
        var clock = new FakeClock();
        var cache = new PublicSnapshotCache();
        await Public(api, cache, clock).GetAsync("Mobile");

        api.PublicStatus = ProductApiStatus.Unreachable;
        clock.Now += TimeSpan.FromHours(1);
        Assert.NotNull(await Public(api, cache, clock).GetAsync("Mobile"));
        Assert.Null(await Public(api, new PublicSnapshotCache(), clock).GetAsync("Mobile"));
    }

    [Fact]
    public async Task Update_check_waits_for_the_interval()
    {
        var api = new FakeApi();
        var clock = new FakeClock();
        var session = Session(api, new RuntimeSnapshotCache(), clock: clock);
        await session.EnsureLoadedAsync("Mobile");
        api.Calls.Clear();

        clock.Now += TimeSpan.FromSeconds(60);
        Assert.Null(await session.CheckForUpdateAsync("Mobile"));
        Assert.Empty(api.Calls);

        clock.Now += TimeSpan.FromSeconds(61);
        Assert.Null(await session.CheckForUpdateAsync("Mobile")); // same snapshot, same roles: nothing changed
        Assert.Equal(new[] { "context" }, api.Calls);
    }

    [Fact]
    public async Task Update_check_picks_up_a_new_snapshot()
    {
        var api = new FakeApi();
        var clock = new FakeClock();
        var cache = new RuntimeSnapshotCache();
        var session = Session(api, cache, clock: clock);
        var before = await session.EnsureLoadedAsync("Mobile");
        RuntimeSnapshotChange? raised = null;
        session.SnapshotChanged += c => raised = c;

        api.SnapshotIdOverride = "8";
        clock.Now += TimeSpan.FromMinutes(3);
        var change = await session.CheckForUpdateAsync("Mobile");

        Assert.NotNull(change);
        Assert.True(change!.SnapshotChanged);
        Assert.Equal(before!.SnapshotId, change.OldSnapshotId);
        Assert.Equal("8", change.NewSnapshotId);
        Assert.Same(change, raised);
        Assert.Equal("8", session.ViewOf("Mobile")!.SnapshotId);
        Assert.Equal("8", cache.Get(1, 1)!.SnapshotId);
    }

    [Fact]
    public async Task Update_check_uses_a_snapshot_another_user_already_loaded()
    {
        var cache = new RuntimeSnapshotCache();
        var clock = new FakeClock();
        var api = new FakeApi();
        var session = Session(api, cache, clock: clock);
        await session.EnsureLoadedAsync("Mobile");

        await Session(new FakeApi { SnapshotIdOverride = "8" }, cache).EnsureLoadedAsync("Mobile"); // someone else, after a publish

        api.SnapshotIdOverride = "8";
        api.Calls.Clear();
        clock.Now += TimeSpan.FromMinutes(3);
        Assert.Equal("8", (await session.CheckForUpdateAsync("Mobile"))!.NewSnapshotId);
        Assert.Equal(new[] { "context" }, api.Calls);
    }

    [Fact]
    public async Task Update_check_picks_up_changed_roles_on_the_same_snapshot()
    {
        var api = new FakeApi { ContextFile = "context.no-role.mobile.json" };
        var clock = new FakeClock();
        var session = Session(api, new RuntimeSnapshotCache(), clock: clock);
        await session.EnsureLoadedAsync("Mobile");

        api.ContextFile = "context.field-partner.mobile.json"; // an admin gave the user a role
        clock.Now += TimeSpan.FromMinutes(3);
        var change = await session.CheckForUpdateAsync("Mobile");

        Assert.NotNull(change);
        Assert.False(change!.SnapshotChanged);
        Assert.Equal("home/field-partner", session.ViewOf("Mobile")!.LandingRoute);
    }

    [Fact]
    public async Task Failed_update_check_keeps_the_current_view()
    {
        var api = new FakeApi();
        var clock = new FakeClock();
        var session = Session(api, new RuntimeSnapshotCache(), clock: clock);
        var before = await session.EnsureLoadedAsync("Mobile");

        api.ContextStatus = ProductApiStatus.Unreachable;
        clock.Now += TimeSpan.FromMinutes(3);
        Assert.Null(await session.CheckForUpdateAsync("Mobile"));
        Assert.Same(before, session.ViewOf("Mobile"));
        Assert.Equal(RuntimeSessionStatus.Ready, session.StatusOf("Mobile"));
    }

    [Fact]
    public async Task Loads_once_and_shares_concurrent_callers()
    {
        var api = new FakeApi();
        var session = Session(api, new RuntimeSnapshotCache());

        var views = await Task.WhenAll(session.EnsureLoadedAsync("Mobile"), session.EnsureLoadedAsync("Mobile"), session.EnsureLoadedAsync("Mobile"));
        await session.EnsureLoadedAsync("Mobile");

        Assert.All(views, v => Assert.Same(views[0], v));
        Assert.Equal(RuntimeSessionStatus.Ready, session.StatusOf("Mobile"));
        Assert.Equal(new[] { "context", "snapshot" }, api.Calls.OrderBy(c => c));
    }

    [Fact]
    public async Task New_circuit_reuses_the_cached_snapshot()
    {
        var cache = new RuntimeSnapshotCache();
        await Session(new FakeApi(), cache).EnsureLoadedAsync("Mobile");

        var api = new FakeApi(); // a page reload: new circuit, same server
        var view = await Session(api, cache).EnsureLoadedAsync("Mobile");

        Assert.NotNull(view);
        Assert.Equal(new[] { "context" }, api.Calls);
    }

    [Fact]
    public async Task New_snapshot_id_fetches_the_snapshot_again()
    {
        var cache = new RuntimeSnapshotCache();
        await Session(new FakeApi(), cache).EnsureLoadedAsync("Mobile");

        var api = new FakeApi { SnapshotIdOverride = "8" };
        var view = await Session(api, cache).EnsureLoadedAsync("Mobile");

        Assert.Equal("8", view!.Snapshot.SnapshotId);
        Assert.Equal(new[] { "context", "snapshot" }, api.Calls);
        Assert.Equal("8", cache.Get(1, 1)!.SnapshotId);
    }

    [Fact]
    public async Task Failure_is_reported_and_retried_on_next_call()
    {
        var api = new FakeApi { ContextStatus = ProductApiStatus.Unauthorized };
        var session = Session(api, new RuntimeSnapshotCache());

        Assert.Null(await session.EnsureLoadedAsync("Mobile"));
        Assert.Equal(RuntimeSessionStatus.Failed, session.StatusOf("Mobile"));
        Assert.Equal(ProductApiStatus.Unauthorized, session.ErrorOf("Mobile")!.Status);

        api.ContextStatus = ProductApiStatus.Ok;
        Assert.NotNull(await session.EnsureLoadedAsync("Mobile"));
        Assert.Null(session.ErrorOf("Mobile"));
    }

    [Fact]
    public async Task Sign_out_and_session_expiry_clear_the_session()
    {
        var signOut = new FakeSignOut();
        var refresher = new FakeRefresher();
        var session = Session(new FakeApi(), new RuntimeSnapshotCache(), signOut, refresher);

        await session.EnsureLoadedAsync("Mobile");
        await signOut.SignOutAsync();
        Assert.Equal(RuntimeSessionStatus.NotLoaded, session.StatusOf("Mobile"));

        await session.EnsureLoadedAsync("Mobile");
        await refresher.ExpireAsync();
        Assert.Null(session.ViewOf("Mobile"));
    }

    [Fact]
    public async Task Platforms_load_separately()
    {
        var api = new FakeApi();
        var session = Session(api, new RuntimeSnapshotCache());
        await session.EnsureLoadedAsync("Mobile");
        api.ContextFile = "context.admin.portal.json";
        var portal = await session.EnsureLoadedAsync("Portal");

        Assert.Equal("admin/dashboard", portal!.LandingRoute);
        Assert.Equal("home/field-partner", session.ViewOf("Mobile")!.LandingRoute);
    }
}
