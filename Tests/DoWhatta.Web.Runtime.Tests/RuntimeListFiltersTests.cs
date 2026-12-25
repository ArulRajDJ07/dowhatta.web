using System.Text.Json;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Drop-down filters ("list.filters") and detail lines on list cards ("list.lines").</summary>
public class RuntimeListFiltersTests
{
    [Fact]
    public void Filters_and_lines_are_read_and_bad_entries_are_skipped()
    {
        var rules = RuntimeListRules.Parse("""
            {"list":{"filters":[{"label":"Type","field":"taskType"},{"label":"No field"},{"field":"x"}],
                     "lines":[{"fields":["address"],"icon":"map-marker-alt"},{"fields":["date","taskType"],"icon":"bad icon\"x"},{"fields":[]}]}}
            """);
        Assert.Equal(new[] { "Type" }, rules.Filters.Select(f => f.Label));
        Assert.Equal("taskType", rules.Filters[0].Field);
        Assert.Equal(2, rules.Lines.Count);
        Assert.Equal("map-marker-alt", rules.Lines[0].Icon);
        Assert.Null(rules.Lines[1].Icon);
        Assert.Equal(new[] { "date", "taskType" }, rules.Lines[1].Fields);
        Assert.Empty(RuntimeListRules.Parse("""{"list":{"search":true}}""").Filters);
        Assert.Empty(RuntimeListRules.Parse("""{"list":{"search":true}}""").Lines);
    }

    private static HiggsDynamicSection Tasks() => new()
    {
        Title = "Tasks", IsList = true, Template = HiggsSectionTemplate.Cards,
        Items = new()
        {
            Row("Banner at Lake View", "12 Lake Road", "Outdoor"),
            Row("Flyers at Sunshine", "4 Hill Street", "Indoor"),
        },
        Filters = new()
        {
            new HiggsListFilter { Label = "Type", Options = new() { new() { Value = "Outdoor", Items = new() { 0 } }, new() { Value = "Indoor", Items = new() { 1 } } } },
        },
        Lines = new() { new HiggsCardLine(new() { "address" }, "map-marker-alt") },
    };

    private static List<HiggsDynamicCell> Row(string title, string address, string type) => new()
    {
        new HiggsDynamicCell { Value = new HiggsDisplayValue { Label = "Task", Key = "title", Text = title } },
        new HiggsDynamicCell { Value = new HiggsDisplayValue { Label = "Address", Key = "address", Text = address } },
        new HiggsDynamicCell { Value = new HiggsDisplayValue { Label = "Type", Key = "taskType", Text = type } },
    };

    [Fact]
    public async Task A_filter_draws_as_a_drop_down_with_All_and_each_value()
    {
        var html = await RuntimePageRenderTests.Render(new HiggsDynamicPageModel { Title = "All Tasks", Sections = new() { Tasks() } });
        Assert.Contains("higgs-list-filter", html);
        Assert.Contains("aria-label=\"Filter by Type\"", html);
        Assert.Contains(">Type: All</option>", html);
        Assert.Contains(">Outdoor</option>", html);
        Assert.Contains(">Indoor</option>", html);
        // Both tasks show until a value is chosen.
        Assert.Contains("Banner at Lake View", html);
        Assert.Contains("Flyers at Sunshine", html);
    }

    [Fact]
    public async Task A_card_line_takes_its_value_and_icon_and_the_value_leaves_the_meta_line()
    {
        var html = await RuntimePageRenderTests.Render(new HiggsDynamicPageModel { Title = "All Tasks", Sections = new() { Tasks() } });
        Assert.Contains("higgs-item-card-lines", html);
        Assert.Contains("<i class=\"fas fa-map-marker-alt\" aria-hidden=\"true\"></i>", html);
        Assert.Contains("<span>12 Lake Road</span>", html);
        // The type has no line, so it stays on the meta line; the address is not repeated there.
        Assert.Contains("higgs-item-card-meta mb-0\">Outdoor</p>", html);
        Assert.DoesNotContain("12 Lake Road • Outdoor", html);
    }

    [Fact]
    public async Task A_list_without_filters_or_lines_draws_as_before()
    {
        var section = Tasks();
        section.Filters.Clear();
        section.Lines.Clear();
        var html = await RuntimePageRenderTests.Render(new HiggsDynamicPageModel { Title = "All Tasks", Sections = new() { section } });
        Assert.DoesNotContain("Filter by", html);
        Assert.DoesNotContain("<ul class=\"higgs-item-card-lines", html);
        Assert.Contains("12 Lake Road • Outdoor", html);
    }

}
