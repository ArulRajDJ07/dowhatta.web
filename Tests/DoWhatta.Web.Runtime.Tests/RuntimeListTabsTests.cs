using System.Text.Json;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Tabs over a list ("list.tabs"): each tab holds the rows that match it.</summary>
public class RuntimeListTabsTests
{
    private const string Workflow = """
        {"list":{"tabs":[
          {"label":"Today","field":"scheduledDate","date":"today","except":{"status":"Completed"}},
          {"label":"Upcoming","field":"scheduledDate","date":"upcoming","except":{"status":"Completed"}},
          {"label":"Completed","field":"status","values":["completed"]},
          {"label":"All"},
          {"field":"status","values":["x"]}]}}
        """;

    private static readonly DateTime Today = new(2026, 12, 23);

    private static JsonElement Row(string date, string status)
        => JsonDocument.Parse($$"""{"scheduledDate":"{{date}}T00:00:00","status":"{{status}}"}""").RootElement.Clone();

    [Fact]
    public void Tabs_are_read_in_order_and_a_tab_without_a_label_is_skipped()
    {
        var rules = RuntimeListRules.Parse(Workflow);
        Assert.Equal(new[] { "Today", "Upcoming", "Completed", "All" }, rules.Tabs.Select(t => t.Label));
        Assert.Empty(RuntimeListRules.Parse("""{"list":{"search":true}}""").Tabs);
    }

    [Theory]
    [InlineData("2026-12-23", "Pending", "Today,All")]
    [InlineData("2026-12-23", "Completed", "Completed,All")]
    [InlineData("2026-12-26", "In Progress", "Upcoming,All")]
    [InlineData("2026-12-20", "Pending", "All")]
    public void A_row_lands_in_the_tabs_it_matches(string date, string status, string expected)
    {
        var rules = RuntimeListRules.Parse(Workflow);
        var row = Row(date, status);
        Assert.Equal(expected, string.Join(",", rules.Tabs.Where(t => t.Matches(row, Today)).Select(t => t.Label)));
    }

    [Fact]
    public void A_row_without_a_date_is_in_no_date_tab()
    {
        var tab = RuntimeListRules.Parse(Workflow).Tabs[0];
        using var doc = JsonDocument.Parse("""{"status":"Pending"}""");
        Assert.False(tab.Matches(doc.RootElement, Today));
    }

    [Fact]
    public async Task The_tabs_draw_above_the_list_with_their_counts_and_the_first_tab_s_rows()
    {
        var section = new HiggsDynamicSection
        {
            Title = "Tasks", IsList = true, Template = HiggsSectionTemplate.Cards,
            Items = new()
            {
                new() { new HiggsDynamicCell { Value = new HiggsDisplayValue { Label = "Place", Text = "Lake View Towers" } } },
                new() { new HiggsDynamicCell { Value = new HiggsDisplayValue { Label = "Place", Text = "Sunshine Heights" } } },
            },
            Tabs = new() { new HiggsListTab { Label = "Today", Items = new() { 0 } }, new HiggsListTab { Label = "Completed", Items = new() { 1 } } },
        };
        var html = await RuntimePageRenderTests.Render(new HiggsDynamicPageModel { Title = "My Tasks", Sections = new() { section } });
        Assert.Contains("higgs-tab higgs-tab-active", html);
        Assert.Contains("Completed<span class=\"higgs-tab-count\">1</span>", html);
        Assert.Contains("Lake View Towers", html);
        Assert.DoesNotContain("Sunshine Heights", html);
    }
}
