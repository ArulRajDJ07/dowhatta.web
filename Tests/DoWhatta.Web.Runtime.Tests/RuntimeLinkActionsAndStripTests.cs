using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Common;
using Higgs.Blazor.Components.Controls;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Two generic pieces any product can use from metadata: a row action that opens a link (https, tel or geo only) and the day strip.</summary>
public class RuntimeLinkActionsAndStripTests
{
    private static List<HiggsItemAction> Actions(string rowActions, string rowJson)
    {
        var rules = RuntimeListRules.Parse("{\"rowActions\":" + rowActions + "}");
        var row = JsonDocument.Parse(rowJson).RootElement.Clone();
        return rules.ActionsFor(row, RuntimeTemplateValues.For("/app/home", "u-1", DateTimeOffset.UtcNow));
    }

    private const string Links = """
        [{"key":"go","label":"Navigate","href":"https://www.google.com/maps/dir/?api=1&destination={{Row.latitude}},{{Row.longitude}}"},
         {"key":"call","label":"Call","href":"tel:{{Row.phone}}","style":"success"},
         {"key":"geo","label":"Pin","href":"geo:{{Row.latitude}},{{Row.longitude}}"}]
        """;

    [Fact]
    public void A_link_action_fills_in_the_row_and_sends_nothing()
    {
        var actions = Actions(Links, """{"latitude":13.0827,"longitude":80.2707,"phone":"+91 98765 43210"}""");

        Assert.Equal(new[] { "go", "call", "geo" }, actions.Select(a => a.Key));
        Assert.Equal("https://www.google.com/maps/dir/?api=1&destination=13.0827,80.2707", actions[0].Href);
        Assert.Equal("tel:+919876543210", actions[1].Href);
        Assert.Equal("success", actions[1].Style);
        Assert.Equal("geo:13.0827,80.2707", actions[2].Href);
        Assert.All(actions, a => Assert.Equal("", a.Url));
    }

    [Fact]
    public void A_link_whose_value_is_missing_is_left_out()
    {
        var actions = Actions(Links, """{"latitude":null,"longitude":null,"phone":"9876543210"}""");
        Assert.Equal(new[] { "call" }, actions.Select(a => a.Key));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("http://example.com")]
    [InlineData("file:///etc/passwd")]
    [InlineData("mailto:a@b.c")]
    [InlineData("//example.com")]
    [InlineData("https://user:pw@example.com/")]
    [InlineData("tel:abc")]
    [InlineData("tel:+")]
    [InlineData("geo:1,2;x=y")]
    [InlineData("")]
    public void Unsafe_addresses_are_refused(string href)
    {
        Assert.Null(RuntimeLinkRules.Safe(href));
        Assert.Empty(Actions("[{\"key\":\"x\",\"label\":\"X\",\"href\":" + JsonSerializer.Serialize(href) + "}]", "{}"));
    }

    [Fact]
    public void A_value_from_the_data_cannot_choose_the_scheme()
    {
        var actions = Actions("""[{"key":"x","label":"X","href":"{{Row.target}}"}]""", """{"target":"javascript:alert(1)"}""");
        Assert.Empty(actions);   // escaped to javascript%3Aalert%281%29, which is not an address at all
    }

    [Fact]
    public void The_same_hide_rules_apply_to_a_link()
    {
        var actions = Actions("""[{"key":"call","label":"Call","href":"tel:{{Row.phone}}","hideWhen":{"status":["Completed"]}}]""", """{"phone":"9876543210","status":"Completed"}""");
        Assert.Empty(actions);
    }

    private static (HiggsDynamicPageModel Model, string Html) Build(string rows, string workflow)
    {
        FieldDto F(long id, string name, string entity, string? options = null) => new()
        { FieldId = id, Name = name, EntityFieldName = entity, FieldType = "Label", IsVisible = true, IsActive = true, IsReadOnly = true, Row = 1, DisplayOrder = (int)id, Width = 12, OptionsJson = options };
        using var doc = JsonDocument.Parse(rows);
        var page = new PageDto { Name = "Home", Route = "home", Sections = new() {
            new SectionDto { SectionId = 1, Name = "Next days", LayoutTemplate = 11, IsVisible = true, WorkflowJson = workflow,
                Fields = new() { F(1, "Day", "day"), F(2, "Status", "status", """[{"Text":"Booked","Value":"booked","Style":"success"},{"Text":"Free","Value":"free","Style":"info"}]"""), F(3, "Note", "label") } } } };
        var model = RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto { Name = "Home", Pages = new() { page } }, page), "1", "Mobile",
            new Dictionary<long, RuntimeSectionData> { [1] = new(true, doc.RootElement.Clone()) }, canEdit: false);
        return (model, RuntimePageRenderTests.Render(model).GetAwaiter().GetResult());
    }

    [Fact]
    public void Rows_become_day_chips_tinted_by_their_status()
    {
        var (model, html) = Build("""[{"day":"Tue 29 Dec","status":"booked","label":"1 booked"},{"day":"Wed 30 Dec","status":"free","label":"Free"}]""", """{"list":{"refresh":false}}""");

        Assert.Equal(HiggsSectionTemplate.Strip, model.Sections[0].Template);
        Assert.Contains("higgs-strip-chip higgs-strip-success", html);
        Assert.Contains("higgs-strip-chip higgs-strip-info", html);
        Assert.Contains("Tue 29 Dec", html);
        Assert.Contains("Booked", html);
        Assert.Contains("1 booked", html);
    }

    [Fact]
    public void An_empty_strip_draws_no_chips()
    {
        var (_, html) = Build("[]", """{"list":{"refresh":false}}""");
        Assert.DoesNotContain("class=\"higgs-strip-chip", html);
    }

    [Theory]
    [InlineData(null, "neutral")]
    [InlineData("warning", "warning")]
    [InlineData("nonsense", "neutral")]
    public void Unknown_tones_are_neutral(string? tone, string expected) => Assert.Equal(expected, HiggsStatusBadge.ToneOf(tone));
}
