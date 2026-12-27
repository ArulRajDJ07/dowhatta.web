using System.Net;
using System.Text;
using System.Text.Json;
using DoWhatta.Web.Platform.Service.Settings;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Foundation.Authentication.SignIn;
using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Constants;
using Higgs.Blazor.Foundation.Extension;
using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Foundation.Session.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>
/// A browser that still holds a previous user's session must never hand it to the next person who signs in:
/// the stored context is read in the background, and that read must not replace a sign-in made while it runs
/// (or a sign-out). Same for a token refresh that finishes after the user changed.
/// </summary>
public class SessionRaceTests
{
    private static string StoredSession(string user, string token, string refresh = "r-old", string? refreshUrl = null) =>
        JsonSerializer.Serialize(new DoWhattaContext
        {
            Token = token, RefreshToken = refresh, RefreshTokenUrl = refreshUrl,
            User = new UserModel { Email = user, FirstName = "Old" },
        });

    /// <summary>Browser storage in memory; reading the app context can be held back to play a slow browser.</summary>
    private sealed class FakeStorage : IStorageProvider
    {
        public readonly Dictionary<string, string> Items = new();
        public TaskCompletionSource<bool>? HoldContextReads;
        public readonly TaskCompletionSource<bool> ReadStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<string> GetItemAsync(string key)
        {
            if (key == AppSetting.AppContext && HoldContextReads != null)
            {
                var value = Items.GetValueOrDefault(key);   // what the browser held when the read started
                ReadStarted.TrySetResult(true);
                await HoldContextReads.Task;
                return value!;
            }
            return Items.GetValueOrDefault(key)!;
        }
        public async Task<T> GetItemAsync<T>(string key)
        {
            var json = await GetItemAsync(key);
            return string.IsNullOrWhiteSpace(json) ? default! : JsonSerializer.Deserialize<T>(json)!;
        }
        public Task SetItemAsync(string key, string value) { Items[key] = value; return Task.CompletedTask; }
        public Task SetItemAsync<T>(string key, T value) { Items[key] = JsonSerializer.Serialize(value); return Task.CompletedTask; }
        public Task RemoveItemAsync(string key) { Items.Remove(key); return Task.CompletedTask; }
        public Task ClearAsync() { Items.Clear(); return Task.CompletedTask; }
    }

    private sealed class Rig
    {
        public FakeStorage Storage = new();
        public BrowserStorage Browser;
        public DoWhattaContextService Context;
        public BrowserService Service;
        public Rig(string? storedUser = "9990000001", string storedToken = "token-old")
        {
            if (storedUser != null) Storage.Items[AppSetting.AppContext] = StoredSession(storedUser, storedToken);
            Browser = new BrowserStorage(Storage);
            Context = new DoWhattaContextService(null!, Browser);
            Service = new BrowserService(Browser, Context);
        }
        public DoWhattaContext StoredNow => JsonSerializer.Deserialize<DoWhattaContext>(Storage.Items[AppSetting.AppContext])!;

        /// <summary>The page reads the context (starting the background load) while the browser is slow to answer.</summary>
        public async Task StartSlowLoadAsync()
        {
            Storage.HoldContextReads = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = Context.Current;
            await Storage.ReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        public async Task FinishLoadAsync()
        {
            Storage.HoldContextReads!.SetResult(true);
            await Task.Delay(100);   // let the background load finish
        }
    }

    private static readonly TokenRequestModel Tenant = new() { TokenUrl = "http://x/acquiretoken", RefreshTokenUrl = "http://x/acquiretoken", TenantURL = "http://x" };

    private sealed class FakeTokens(string token) : ITokenService
    {
        public Task<TokenModel?> GetToken(TokenRequestModel tenant, AcquireTokenDTO dto) => Task.FromResult<TokenModel?>(new TokenModel { Token = token, RefreshToken = "r-new" });
        public Task<SignInResult> RequestTokenAsync(TokenRequestModel tenant, AcquireTokenDTO dto, CancellationToken cancellationToken = default)
            => Task.FromResult(new SignInResult(SignInStatus.Success, new TokenModel { Token = token, RefreshToken = "r-new" }));
        public Task<TokenModel?> GetRefreshToken() => Task.FromResult<TokenModel?>(null);
        public Task RevokeToken() => Task.CompletedTask;
    }

    [Fact]
    public async Task Password_sign_in_while_the_old_session_is_loading_keeps_the_new_user()
    {
        var rig = new Rig();
        await rig.StartSlowLoadAsync();

        var result = await new SignInService(new FakeTokens("token-new"), rig.Service, NullLogger<SignInService>.Instance)
            .SignInAsync(Tenant, "9990000002", "pw");
        await rig.FinishLoadAsync();

        Assert.True(result.Succeeded);
        Assert.Equal("token-new", rig.Context.Current.Token);
        Assert.Equal("9990000002", rig.Context.Current.User.Email);
        Assert.Equal("token-new", rig.StoredNow.Token);
        Assert.Equal("9990000002", rig.StoredNow.User.Email);
    }

    [Fact]
    public async Task Code_sign_in_while_the_old_session_is_loading_keeps_the_new_user()
    {
        var rig = new Rig();
        await rig.StartSlowLoadAsync();

        var ok = await new RuntimeSignIn(rig.Service, new DoWhattaAPISetting { BaseUrl = "http://x", TokenUrl = "http://x/acquiretoken", RefreshTokenUrl = "http://x/refreshtoken" },
            NullLogger<RuntimeSignIn>.Instance).SignInAsync("token-new", "r-new", "9990000002");
        await rig.FinishLoadAsync();

        Assert.True(ok);
        Assert.Equal("token-new", rig.Context.Current.Token);
        Assert.Equal("9990000002", rig.Context.Current.User.Email);
        Assert.Equal("r-new", rig.Context.Current.RefreshToken);
        Assert.Equal("9990000002", rig.StoredNow.User.Email);
    }

    [Fact]
    public async Task A_late_load_never_replaces_a_context_that_was_set_meanwhile()
    {
        var rig = new Rig();
        await rig.StartSlowLoadAsync();

        rig.Context.SetContext(new DoWhattaContext { Token = "token-new", User = new UserModel { Email = "9990000002" } });
        await rig.FinishLoadAsync();

        Assert.Equal("token-new", rig.Context.Current.Token);
        Assert.Equal("9990000002", rig.Context.Current.User.Email);
    }

    [Fact]
    public async Task A_late_load_does_not_bring_back_a_session_that_was_signed_out()
    {
        var rig = new Rig();
        await rig.StartSlowLoadAsync();

        await rig.Browser.Clear();          // sign-out empties the storage, then clears the context
        rig.Context.ClearContext();
        await rig.FinishLoadAsync();

        Assert.True(string.IsNullOrEmpty(rig.Context.Current.Token));
    }

    [Fact]
    public async Task Plain_sign_in_reload_and_sign_out_still_work()
    {
        var rig = new Rig(storedUser: null);
        await rig.Context.InitializeAsync();
        Assert.True(string.IsNullOrEmpty(rig.Context.Current.Token));

        await new SignInService(new FakeTokens("token-new"), rig.Service, NullLogger<SignInService>.Instance).SignInAsync(Tenant, "9990000002", "pw");
        Assert.Equal("9990000002", rig.Context.Current.User.Email);

        // "Reload": a new context service over the same storage reads the saved session.
        var reloaded = new DoWhattaContextService(null!, rig.Browser);
        await reloaded.InitializeAsync();
        Assert.Equal("token-new", reloaded.Current.Token);
        Assert.Equal("9990000002", reloaded.Current.User.Email);

        reloaded.ClearContext();
        await rig.Browser.Clear();
        var after = new DoWhattaContextService(null!, rig.Browser);
        await after.InitializeAsync();
        Assert.True(string.IsNullOrEmpty(after.Current.Token));
    }

    // ---- a silent refresh that finishes after the user changed ----

    /// <summary>A refresh endpoint that answers only when told to.</summary>
    private sealed class SlowRefreshServer : IDisposable
    {
        private readonly HttpListener _listener = new();
        public readonly string Url;
        public readonly TaskCompletionSource<bool> Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource<bool> Called = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public SlowRefreshServer()
        {
            var port = new Random().Next(20000, 40000);
            while (true)
            {
                try { Url = $"http://localhost:{port}/"; _listener.Prefixes.Add(Url); _listener.Start(); break; }
                catch (HttpListenerException) { _listener.Prefixes.Clear(); port++; }
            }
            _ = Task.Run(async () =>
            {
                var ctx = await _listener.GetContextAsync();
                Called.TrySetResult(true);
                await Release.Task;
                var body = Encoding.UTF8.GetBytes("""{"token":"token-refreshed-old-user","refreshToken":"r-refreshed-old-user"}""");
                ctx.Response.ContentType = "application/json";
                await ctx.Response.OutputStream.WriteAsync(body);
                ctx.Response.Close();
            });
        }
        public void Dispose() => _listener.Close();
    }

    private static SessionTokenRefresher RefresherFor(Rig rig) =>
        new(rig.Context, rig.Browser, new SessionStorageOptions(), NullLogger<SessionTokenRefresher>.Instance);

    [Fact]
    public async Task A_refresh_that_finishes_after_a_new_sign_in_does_not_overwrite_the_new_session()
    {
        using var server = new SlowRefreshServer();
        var rig = new Rig(storedUser: null);
        rig.Storage.Items[AppSetting.AppContext] = StoredSession("9990000001", "token-old", "r-old", server.Url + "refreshtoken");
        await rig.Context.InitializeAsync();
        var refresher = RefresherFor(rig);

        var refresh = refresher.RefreshAsync("token-old");
        await server.Called.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await new SignInService(new FakeTokens("token-new"), rig.Service, NullLogger<SignInService>.Instance).SignInAsync(Tenant, "9990000002", "pw");
        server.Release.SetResult(true);
        var refreshed = await refresh;

        Assert.False(refreshed);
        Assert.Equal("token-new", rig.Context.Current.Token);
        Assert.Equal("r-new", rig.Context.Current.RefreshToken);
        Assert.Equal("9990000002", rig.Context.Current.User.Email);
        Assert.Equal("token-new", rig.StoredNow.Token);
        Assert.Equal("9990000002", rig.StoredNow.User.Email);
    }

    [Fact]
    public async Task A_refresh_that_finishes_after_sign_out_does_not_save_the_session_again()
    {
        using var server = new SlowRefreshServer();
        var rig = new Rig(storedUser: null);
        rig.Storage.Items[AppSetting.AppContext] = StoredSession("9990000001", "token-old", "r-old", server.Url + "refreshtoken");
        await rig.Context.InitializeAsync();
        var refresher = RefresherFor(rig);

        var refresh = refresher.RefreshAsync("token-old");
        await server.Called.Task.WaitAsync(TimeSpan.FromSeconds(5));

        rig.Context.ClearContext();
        await rig.Browser.Clear();
        server.Release.SetResult(true);
        await refresh;

        Assert.DoesNotContain(AppSetting.AppContext, rig.Storage.Items.Keys);
        Assert.True(string.IsNullOrEmpty(rig.Context.Current.Token));
    }

    [Fact]
    public async Task A_refresh_does_not_adopt_a_token_pair_another_tab_saved_for_a_different_user()
    {
        var rig = new Rig(storedUser: null);
        // This circuit: user 1. Storage (shared with other tabs) now holds user 2's pair.
        rig.Context.SetContext(new DoWhattaContext { Token = "token-1", RefreshToken = "r-1", User = new UserModel { Email = "9990000001" } });
        rig.Storage.Items[AppSetting.AppContext] = StoredSession("9990000002", "token-2", "r-2");

        var ok = await RefresherFor(rig).RefreshAsync("token-1", rejected: false);   // nothing to refresh with: no URL

        Assert.False(ok);
        Assert.Equal("token-1", rig.Context.Current.Token);
        Assert.Equal("r-1", rig.Context.Current.RefreshToken);
    }
}
