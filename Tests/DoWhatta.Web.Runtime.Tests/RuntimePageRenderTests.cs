using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Builder;
using Higgs.Blazor.Common;
using Higgs.Blazor.Components.Platform.Dynamic;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Draws published pages with the real Higgs components, so a control that crashes or draws nothing fails here.</summary>
public class RuntimePageRenderTests
{
    private static readonly ApplicationContextSnapshotDto Snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    public static TheoryData<string> Routes()
    {
        var data = new TheoryData<string>();
        foreach (var route in Snapshot.Features.SelectMany(f => f.Pages).Select(p => p.Route).Distinct()) data.Add(route!);
        return data;
    }

    private static HiggsDynamicPageModel Model(string route)
    {
        var match = Snapshot.Features.SelectMany(f => f.Pages.Select(p => new RuntimePageRef(f, p))).First(x => x.Page.Route == route);
        return RuntimePageBuilder.Build(match, "6", "Mobile");
    }

    private static async Task<string> RenderAsync(HiggsDynamicPageModel model)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime, NoJs>();
        services.AddSingleton<IHiggsDataDispatcher, NoData>();
        services.AddSingleton<NavigationManager, NoNavigation>();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync<HiggsDynamicPage>(ParameterView.FromDictionary(new Dictionary<string, object?> { ["Model"] = model }));
            return WebUtility.HtmlDecode(root.ToHtmlString());
        });
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Every_published_page_draws_every_field(string route)
    {
        var model = Model(route);
        var html = await RenderAsync(model);
        Assert.Contains(model.Title, html);
        foreach (var name in model.Sections.SelectMany(s => s.IsList ? s.Columns : s.Cells.Select(c => c.Field?.DisplayName ?? c.Value!.Label)))
            Assert.Contains(name, html);
    }

    [Fact]
    public async Task Add_apartment_draws_one_control_for_each_input()
    {
        var model = Model("apartments/add");
        var html = await RenderAsync(model);
        var inputs = model.Sections.SelectMany(s => s.Cells).Count(c => c.Field != null);
        Assert.True(Regex.Matches(html, "<(input|select|textarea)[ >]").Count >= inputs, html);
        Assert.Contains("Save", html);
    }

    private sealed class NoNavigation : NavigationManager
    {
        public NoNavigation() => Initialize("http://localhost/", "http://localhost/app");
    }

    private sealed class NoJs : IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) => default;
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }

    private sealed class NoData : IHiggsDataDispatcher
    {
        public Task<IEnumerable<HiggsDataTemplate>> LoadDataAsync(HiggsField field, string? search = null) => Task.FromResult(Enumerable.Empty<HiggsDataTemplate>());
    }
}
