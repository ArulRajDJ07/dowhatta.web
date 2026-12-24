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

    internal static Task<string> Render(HiggsDynamicPageModel model) => RenderAsync(model);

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

    [Theory]
    [InlineData(null, HiggsSectionTemplate.Card)]
    [InlineData(0, HiggsSectionTemplate.Card)]
    [InlineData(2, HiggsSectionTemplate.Plain)]
    [InlineData(3, HiggsSectionTemplate.Table)]
    [InlineData(4, HiggsSectionTemplate.Collapsible)]
    [InlineData(5, HiggsSectionTemplate.Greeting)]
    [InlineData(6, HiggsSectionTemplate.Highlight)]
    [InlineData(7, HiggsSectionTemplate.Tiles)]
    [InlineData(8, HiggsSectionTemplate.Cards)]
    [InlineData(9, HiggsSectionTemplate.Profile)]
    [InlineData(99, HiggsSectionTemplate.Card)]
    public void Layout_template_numbers_map_to_higgs_templates(int? number, HiggsSectionTemplate expected)
        => Assert.Equal(expected, RuntimePageBuilder.TemplateOf(number));

    [Theory]
    [InlineData(3, true, "col-12 col-md-3")]
    [InlineData(3, false, "col-6 col-md-3")]
    [InlineData(6, false, "col-6 col-md-6")]
    [InlineData(8, false, "col-12 col-md-8")]
    [InlineData(40, true, "col-12 col-md-12")]
    public void Inputs_stack_on_a_phone_and_values_go_two_to_a_row(int width, bool input, string expected)
        => Assert.Equal(expected, new HiggsDynamicCell { Width = width, Field = input ? new HiggsField() : null }.ColumnClass);

    [Fact]
    public async Task Fields_of_one_row_share_a_grid_row()
    {
        var model = Model("apartments/add");
        var html = await RenderAsync(model);
        Assert.Equal(model.Sections.Sum(s => s.Cells.Select(c => c.Row).Distinct().Count()), Regex.Matches(html, "class=\"[^\"]*\\brow\\b[^\"]*\"").Count);
    }

    [Theory]
    [InlineData(HiggsSectionTemplate.Card, "class=\"card card-style\"")]
    [InlineData(HiggsSectionTemplate.Table, "<th scope=\"col\"")]
    [InlineData(HiggsSectionTemplate.Collapsible, "<summary")]
    [InlineData(HiggsSectionTemplate.Plain, "<h2")]
    public async Task Each_template_draws_the_records(HiggsSectionTemplate template, string expected)
    {
        var model = Model("tasks");
        var section = Assert.Single(model.Sections);
        section.Template = template;
        section.Items = new() { section.Columns.Select(c => new HiggsDynamicCell { Width = 3, Value = new HiggsDisplayValue { Label = c, Text = "value of " + c } }).ToList() };
        var html = await RenderAsync(model);
        Assert.Contains(expected, html);
        Assert.Equal(template is HiggsSectionTemplate.Plain, !html.Contains("card-style"));
        Assert.All(section.Columns, c => Assert.Contains("value of " + c, html));
    }


    private static HiggsDynamicPageModel OneField(HiggsFieldType type, string? value = null, string? options = """[{"Text":"Red","Value":"r"},{"Text":"Blue","Value":"b"}]""")
        => new()
        {
            Title = "T",
            Sections = { new HiggsDynamicSection { Cells = { new HiggsDynamicCell { Field = new HiggsField { FieldName = "Colour", DisplayName = "Colour", FieldType = type, Value = value, OptionsJson = options } } } } }
        };

    [Fact]
    public async Task A_choice_with_the_higgs_actions_class_is_drawn_as_buttons_in_place_of_Save()
    {
        var model = OneField(HiggsFieldType.RadioButton, options: """[{"Text":"Accept","Value":"Accept"},{"Text":"Negotiate","Value":"Negotiate"},{"Text":"Reject","Value":"Reject"}]""");
        model.Sections[0].Cells[0].Field!.CssClass = "higgs-actions";
        var html = await RenderAsync(model);
        foreach (var label in new[] { "Accept", "Negotiate", "Reject" })
            Assert.Matches(new Regex(@"<button[^>]*higgs-action-choice-btn[^>]*>" + label + "</button>"), html);
        Assert.DoesNotContain("type=\"radio\"", html);
        Assert.DoesNotMatch(new Regex(@">\s*Save\s*</button>"), html);
    }

    [Fact]
    public async Task A_choice_without_the_class_still_gets_the_Save_button()
    {
        var html = await RenderAsync(OneField(HiggsFieldType.RadioButton));
        Assert.Contains("type=\"radio\"", html);
        Assert.Matches(new Regex(@">\s*Save\s*</button>"), html);
        Assert.DoesNotMatch(new Regex("<button[^>]*higgs-action-choice-btn"), html);
    }

    [Theory]
    [InlineData(HiggsFieldType.RadioButton, "radio")]
    [InlineData(HiggsFieldType.CheckBoxSingleSelect, "checkbox")]
    [InlineData(HiggsFieldType.CheckBoxMultiSelect, "checkbox")]
    [InlineData(HiggsFieldType.MultiSelect, "checkbox")]
    public async Task Choice_fields_show_every_option_with_its_label(HiggsFieldType type, string inputType)
    {
        var html = await RenderAsync(OneField(type, "b"));
        Assert.Equal(2, Regex.Matches(html, $"type=\"{inputType}\"").Count);
        Assert.Matches("<label class=\"form-check-label\" for=\"[^\"]+\">Red</label>", html);
        Assert.Matches("value=\"b\" checked", html);
        Assert.DoesNotMatch("value=\"r\" checked", html);
    }

    [Fact]
    public async Task A_choice_field_without_options_says_so()
        => Assert.Contains("No choices available", await RenderAsync(OneField(HiggsFieldType.RadioButton, options: null)));

    [Theory]
    [InlineData(HiggsFieldType.Currency, "fa-money-bill", "number")]
    [InlineData(HiggsFieldType.Percentage, "fa-percent", "number")]
    [InlineData(HiggsFieldType.Time, null, "time")]
    [InlineData(HiggsFieldType.DateTime, null, "datetime-local")]
    [InlineData(HiggsFieldType.Telephone, null, "tel")]
    public async Task Typed_inputs_use_the_matching_control(HiggsFieldType type, string? icon, string inputType)
    {
        var html = await RenderAsync(OneField(type, options: null));
        Assert.Contains($"type=\"{inputType}\"", html);
        if (icon != null) Assert.Contains(icon, html);
    }

    [Fact]
    public async Task A_place_links_to_a_map()
    {
        var model = new HiggsDynamicPageModel { Title = "T", Sections = { new HiggsDynamicSection { Cells = {
            new HiggsDynamicCell { Value = new HiggsDisplayValue { Label = "Where", FieldType = HiggsFieldType.Map, Text = "Anna Nagar, Chennai" } },
            new HiggsDynamicCell { Value = new HiggsDisplayValue { Label = "Empty", FieldType = HiggsFieldType.Map } } } } } };
        var html = await RenderAsync(model);
        Assert.Contains("https://www.google.com/maps/search/?api=1&query=Anna%20Nagar%2C%20Chennai", html);
        Assert.Single(Regex.Matches(html, "Open in Maps"));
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
    private static HiggsDynamicPageModel ListPage(int count, HiggsSectionTemplate template) => new()
    {
        Title = "Tasks",
        Sections =
        {
            new HiggsDynamicSection
            {
                Title = "My tasks",
                IsList = true,
                Template = template,
                Columns = { "Name" },
                Items = Enumerable.Range(1, count)
                    .Select(n => new List<HiggsDynamicCell> { new() { Value = new HiggsDisplayValue { Label = "Name", Text = $"Task-{n:000}" } } })
                    .ToList()
            }
        }
    };

    [Theory]
    [InlineData(HiggsSectionTemplate.Card)]
    [InlineData(HiggsSectionTemplate.Table)]
    public async Task A_short_list_draws_every_item(HiggsSectionTemplate template)
    {
        var html = await RenderAsync(ListPage(HiggsDynamicSectionView.VirtualizeAfter, template));
        Assert.Equal(HiggsDynamicSectionView.VirtualizeAfter, Regex.Matches(html, "Task-\\d{3}").Count);
    }

    [Theory]
    [InlineData(HiggsSectionTemplate.Card)]
    [InlineData(HiggsSectionTemplate.Table)]
    public async Task A_long_list_draws_only_what_fits_on_screen(HiggsSectionTemplate template)
    {
        var html = await RenderAsync(ListPage(500, template));
        var drawn = Regex.Matches(html, "Task-\\d{3}").Count;
        Assert.True(drawn < 100, $"{drawn} of 500 items drawn");
    }
}
