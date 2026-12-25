using System.Net;
using DoWhatta.Web.Studio.Modules;
using Higgs.Blazor.Components.Platform.Mobile;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>The footer's words under its icons can be turned off; they are on by default, as before.</summary>
public class FooterLabelsTests
{
    private static async Task<string> Item(bool? showName)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<NavigationManager, NoNavigation>();
        services.AddSingleton<Microsoft.JSInterop.IJSRuntime, NoJs>();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var p = new Dictionary<string, object?> { ["Name"] = "Tasks", ["Icon"] = "fas fa-tasks" };
        if (showName is { } s) p["ShowName"] = s;
        return await renderer.Dispatcher.InvokeAsync(async () =>
            WebUtility.HtmlDecode((await renderer.RenderComponentAsync<HiggsFooterMenuItem>(ParameterView.FromDictionary(p))).ToHtmlString()));
    }

    [Fact]
    public async Task By_default_the_name_shows_under_the_icon_as_before()
    {
        var html = await Item(null);
        Assert.Contains("<span>Tasks</span>", html);
        Assert.DoesNotContain("<span class=\"visually-hidden\">", html);
        Assert.DoesNotContain("title=", html);
    }

    [Fact]
    public async Task Icon_only_keeps_the_name_for_screen_readers_and_as_a_tooltip()
    {
        var html = await Item(false);
        Assert.DoesNotContain("<span>Tasks</span>", html);
        Assert.Contains("<span class=\"visually-hidden\">Tasks</span>", html);
        Assert.Contains("title=\"Tasks\"", html);
    }

    [Fact]
    public void Every_product_shows_footer_words_but_Konnet_which_shows_icons_only()
    {
        Assert.All(ProductModuleRegistry.All.Where(m => !string.Equals(m.Code, "KonnetIn", StringComparison.OrdinalIgnoreCase)), m => Assert.True(m.FooterLabels, m.Code));
        Assert.False(ProductModuleRegistry.Resolve("KonnetIn").FooterLabels);
        Assert.True(ProductModuleRegistry.Default.FooterLabels);
    }

    private sealed class NoNavigation : NavigationManager
    {
        public NoNavigation() => Initialize("http://localhost/", "http://localhost/app");
        protected override void NavigateToCore(string uri, bool forceLoad) { }
    }

    private sealed class NoJs : Microsoft.JSInterop.IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }
}
