using System.Net;
using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using DoWhatta.Web.Studio.Components.Runtime;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>The chat assistant on the web: the service that talks to api/product/chat, the preview rows, and when the panel is drawn at all.</summary>
public class RuntimeChatTests
{
    private sealed class Api : IProductApiClient
    {
        public ProductApiStatus Status = ProductApiStatus.Ok;
        public object? Reply;
        public readonly List<(string Method, string Path, string Body)> Calls = new();
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken ct = default) => SendAsync<T>(HttpMethod.Get, path, null, ct);
        public Task<ProductApiResult<T>> SendAsync<T>(HttpMethod method, string path, object? body = null, CancellationToken ct = default)
        {
            Calls.Add((method.Method, path, body is null ? "" : JsonSerializer.Serialize(body)));
            if (Status != ProductApiStatus.Ok) return Task.FromResult(new ProductApiResult<T>(Status));
            var value = JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(Reply), new JsonSerializerOptions(JsonSerializerDefaults.Web));
            return Task.FromResult(new ProductApiResult<T>(ProductApiStatus.Ok, value, 200));
        }
    }

    private static readonly object On = new { enabled = true, available = true, name = "Konnet Assistant", welcome = "Hi!", placeholder = "Ask", suggestions = new[] { "What are my tasks?" } };

    [Fact]
    public async Task The_config_comes_from_the_API_and_is_kept()
    {
        var api = new Api { Reply = On };
        var chat = new RuntimeChat(api);
        var config = await chat.GetConfigAsync();
        Assert.True(config.Enabled);
        Assert.Equal("Konnet Assistant", config.Name);
        Assert.Equal(["What are my tasks?"], config.Suggestions);
        await chat.GetConfigAsync();
        Assert.Single(api.Calls);
        Assert.Equal("api/product/chat/config", api.Calls[0].Path);
    }

    [Theory]
    [InlineData(ProductApiStatus.NotFound, 1)]       // this API has no chat: remembered, not asked again
    [InlineData(ProductApiStatus.Unreachable, 2)]    // a hiccup: asked again next time
    [InlineData(ProductApiStatus.Unauthorized, 2)]
    public async Task No_chat_or_a_failure_means_no_chat_panel_and_never_an_error(ProductApiStatus status, int callsAfterTwoAsks)
    {
        var api = new Api { Status = status };
        var chat = new RuntimeChat(api);
        Assert.False((await chat.GetConfigAsync()).Enabled);
        Assert.False((await chat.GetConfigAsync()).Enabled);
        Assert.Equal(callsAfterTwoAsks, api.Calls.Count);
    }

    [Fact]
    public async Task Sending_posts_the_text_history_only_and_returns_the_reply_with_its_previews()
    {
        var api = new Api { Reply = new { status = "ok", reply = "I prepared it.", pending = new[] { new { id = "p1", tool = "apartments_add_save", title = "Add apartment", action = "POST /api/product/apartments",
            values = new { ApartmentName = "Lake View" }, arguments = new { ApartmentName = "Lake View" }, token = "tok", expiresAtUtc = "2026-12-25T10:00:00Z" } } } };
        var reply = await new RuntimeChat(api).SendAsync([new("user", "add apartment Lake View")]);
        Assert.Equal("ok", reply.Status);
        var pending = Assert.Single(reply.Pending!);
        Assert.Equal([("Apartment name", "Lake View")], pending.Rows());
        Assert.Equal("""{"messages":[{"role":"user","text":"add apartment Lake View"}]}""", api.Calls[0].Body);
        Assert.DoesNotContain("tok", api.Calls[0].Body);
    }

    [Fact]
    public async Task A_failed_send_is_a_polite_line_not_an_exception_and_shows_no_server_text()
    {
        var reply = await new RuntimeChat(new Api { Status = ProductApiStatus.Failed }).SendAsync([new("user", "hi")]);
        Assert.Equal("error", reply.Status);
        Assert.Equal(RuntimeChat.Unreachable, reply.Reply);
        Assert.Empty(reply.Pending!);
    }

    [Fact]
    public async Task Confirm_sends_the_tool_the_exact_values_and_the_token_and_reports_the_outcome()
    {
        var pending = new RuntimeChatPending("p1", "apartments_add_save", "Add apartment", "POST /x", JsonDocument.Parse("""{"ApartmentName":"Lake View"}""").RootElement,
            JsonDocument.Parse("""{"ApartmentName":"Lake View"}""").RootElement, "tok", "");
        var api = new Api { Reply = new { status = "done", message = "Done. It has been saved." } };
        var result = await new RuntimeChat(api).ConfirmAsync(pending);
        Assert.Equal("done", result.Status);
        Assert.Equal("""{"tool":"apartments_add_save","arguments":{"ApartmentName":"Lake View"},"token":"tok"}""", api.Calls[0].Body);
        Assert.Equal("api/product/chat/confirm", api.Calls[0].Path);

        var failed = await new RuntimeChat(new Api { Status = ProductApiStatus.Unreachable }).ConfirmAsync(pending);
        Assert.Equal("error", failed.Status);
    }

    [Fact]
    public void The_preview_shows_every_value_in_full_with_plain_labels()
    {
        var values = JsonDocument.Parse("""{"ApartmentName":"Lake View","total_households":120,"Active":true,"Note":null,"Address":{"City":"Pune"},"Description":"A very long description that must not be cut off by the preview card at any length at all, not even this one."}""").RootElement;
        var rows = RuntimeChatText.Rows(values);
        Assert.Equal(("Apartment name", "Lake View"), rows[0]);
        Assert.Equal(("Total households", "120"), rows[1]);
        Assert.Equal(("Active", "Yes"), rows[2]);
        Assert.Equal(("Note", "—"), rows[3]);
        Assert.Equal(("Address", """{"City":"Pune"}"""), rows[4]);
        Assert.EndsWith("not even this one.", rows[5].Text);
    }

    // ---- the panel: drawn only when the metadata says so ----

    private sealed class Chat(RuntimeChatConfig config) : IRuntimeChat
    {
        public Task<RuntimeChatConfig> GetConfigAsync(CancellationToken ct = default) => Task.FromResult(config);
        public Task<RuntimeChatReply> SendAsync(IReadOnlyList<RuntimeChatMessage> h, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<RuntimeChatConfirmReply> ConfirmAsync(RuntimeChatPending p, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class Session(bool ready) : IRuntimeSession
    {
        public RuntimeSessionStatus StatusOf(string platform) => ready ? RuntimeSessionStatus.Ready : RuntimeSessionStatus.NotLoaded;
        public RuntimeLoadError? ErrorOf(string platform) => null;
        public RuntimeView? ViewOf(string platform) => ready ? RuntimeView.ForPublic(platform, new ApplicationContextSnapshotDto { SnapshotId = "s" }) : null;
        public Task<RuntimeView?> EnsureLoadedAsync(string platform, CancellationToken ct = default) => Task.FromResult(ViewOf(platform));
        public void Reset() { }
        public Task<RuntimeSnapshotChange?> CheckForUpdateAsync(string platform, CancellationToken ct = default) => Task.FromResult<RuntimeSnapshotChange?>(null);
        public event Action? Changed { add { } remove { } }
        public event Action<RuntimeSnapshotChange>? SnapshotChanged { add { } remove { } }
    }

    private static async Task<string> RenderPanel(RuntimeChatConfig config, bool signedIn = true, bool visible = true, Action<IRuntimeChatLauncher>? launcher = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IRuntimeChat>(new Chat(config));
        services.AddSingleton<IRuntimeSession>(new Session(signedIn));
        services.AddSingleton<IRuntimeChatLauncher, RuntimeChatLauncher>();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<RuntimeChatPanel>(ParameterView.FromDictionary(new Dictionary<string, object?> { ["Visible"] = visible }));
            launcher?.Invoke(provider.GetRequiredService<IRuntimeChatLauncher>());
            await Task.Delay(50);
            return WebUtility.HtmlDecode(output.ToHtmlString());
        });
    }

    [Fact]
    public async Task Without_the_metadata_setting_the_header_button_is_not_offered_and_nothing_is_drawn()
    {
        var launcher = new RuntimeChatLauncher();
        launcher.SetAvailable(false);
        launcher.Open();
        Assert.False(launcher.IsOpen);                                // cannot open what is not on
        Assert.Equal("", (await RenderPanel(RuntimeChatConfig.Off, launcher: l => l.Open())).Trim());
    }

    [Fact]
    public async Task The_chat_is_a_header_button_and_the_sheet_is_drawn_only_when_opened_for_a_person_it_is_on_for()
    {
        var on = new RuntimeChatConfig(true, true, "Konnet Assistant", "Hi!", "Ask", ["What are my tasks?"]);
        Assert.DoesNotContain("rchat-sheet", await RenderPanel(on));        // closed: nothing on the page, so nothing covers a link or button
        var opened = await RenderPanel(on, launcher: l => l.Open());
        Assert.Contains("rchat-sheet", opened);
        Assert.DoesNotContain("rchat-fab", opened);                          // no floating button any more
        Assert.Equal("", (await RenderPanel(on, visible: false, launcher: l => l.Open())).Trim());       // not on a full-screen flow step
        Assert.Equal("", (await RenderPanel(on, signedIn: false, launcher: l => l.Open())).Trim());      // not before sign-in
    }

    [Fact]
    public void The_launcher_opens_and_closes_only_while_available_and_tells_the_header()
    {
        var l = new RuntimeChatLauncher();
        var changes = 0;
        l.Changed += () => changes++;
        l.Open();
        Assert.False(l.IsOpen);
        l.SetAvailable(true); l.Open();
        Assert.True(l.IsOpen);
        l.SetAvailable(false);
        Assert.False(l.IsOpen);
        Assert.Equal(3, changes);
    }
}
