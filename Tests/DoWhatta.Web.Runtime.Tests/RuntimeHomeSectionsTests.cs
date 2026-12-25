using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>The Greeting, Highlight, Tiles and Cards section types, as a role's home page uses them.</summary>
public class RuntimeHomeSectionsTests
{
    private const string Home = """
        {"date":"2026-12-24","profile":{"id":5,"fullName":"Ramesh Kumar"},
         "todayProgress":{"completed":1,"total":3,"percent":33},
         "myTasks":[{"id":1,"title":"Banner","taskType":"Banner Installation","location":"Sunshine Heights","startTime":"09:00:00","status":"Completed"},
                    {"id":2,"title":"Booth","taskType":"Booth Setup","location":"Royal Residency","startTime":"15:00:00","status":"Pending"}]}
        """;

    private static FieldDto Field(long id, string name, string entity, string type, string? placeholder = null, string? value = null, string? options = null, int row = 1)
        => new() { FieldId = id, Name = name, EntityFieldName = entity, FieldType = type, Placeholder = placeholder, Value = value, OptionsJson = options,
                   IsVisible = true, IsActive = true, IsReadOnly = true, Row = row, DisplayOrder = (int)id, Width = 6 };

    private static SectionDto Section(long id, string title, int template, string? workflow, params FieldDto[] fields)
        => new() { SectionId = id, Name = title, LayoutTemplate = template, WorkflowJson = workflow, IsVisible = true, DisplayOrder = (int)id, Fields = fields.ToList(),
                   Description = template == 5 ? "Field Partner" : null };

    private static (HiggsDynamicPageModel Model, string Html) Build(string profileJson = Home)
    {
        using var doc = JsonDocument.Parse(profileJson);
        var root = doc.RootElement;
        var page = new PageDto
        {
            Name = "Home", Route = "home/field-partner",
            Sections = new()
            {
                Section(1, "Welcome", 5, null, Field(11, "Hi,", "FullName", "Label", placeholder: "there")),
                Section(2, "Today's progress", 6, null, Field(21, "Completed", "Completed", "Label"), Field(22, "Tasks", "Total", "Label"), Field(23, "Progress", "Percent", "ProgressBar", row: 2)),
                Section(3, "Quick actions", 7, null, Field(31, "My Tasks", "AllTasks", "Button", placeholder: "tasks", value: "tasks"), Field(32, "Profile", "Profile", "Button", placeholder: "fas fa-user-circle")),
                Section(4, "Upcoming Tasks", 8, """{"list":{"refresh":false,"viewAll":{"label":"View all","route":"tasks"}}}""",
                    Field(41, "Place", "Location", "Label"), Field(42, "Task", "TaskType", "Label"), Field(43, "Start", "StartTime", "Time"),
                    Field(44, "Status", "Status", "Label", options: """[{"Value":"Completed","Style":"success"},{"Value":"Pending","Style":"warning"}]""")),
            },
        };
        var feature = new FeatureDto { Name = "Partner Home", Pages = new() { page } };
        var data = new Dictionary<long, RuntimeSectionData>
        {
            [1] = new(false, root.GetProperty("profile").Clone()),
            [2] = new(false, root.GetProperty("todayProgress").Clone()),
            [4] = new(true, root.GetProperty("myTasks").Clone()),
        };
        var model = RuntimePageBuilder.Build(new RuntimePageRef(feature, page), "12", "Mobile", data, canEdit: false);
        return (model, RuntimePageRenderTests.Render(model).GetAwaiter().GetResult());
    }

    [Fact]
    public void A_profile_shows_initials_name_and_detail_rows()
    {
        using var doc = JsonDocument.Parse("""{"fullName":"Ramesh Kumar","mobileNumber":"9990000099","city":"Chennai","vehicleType":""}""");
        var page = new PageDto { Name = "Profile", Route = "profile", Sections = new() {
            new SectionDto { SectionId = 1, Name = "Profile", LayoutTemplate = 9, Description = "Field Partner", IsVisible = true, Fields = new() {
                Field(1, "Name", "FullName", "Label"), Field(2, "Mobile", "MobileNumber", "Label"), Field(3, "City", "City", "Label"), Field(4, "Vehicle", "VehicleType", "Label") } } } };
        var model = RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto { Name = "Home", Pages = new() { page } }, page), "1", "Mobile",
            new Dictionary<long, RuntimeSectionData> { [1] = new(false, doc.RootElement.Clone()) }, canEdit: false);
        var html = RuntimePageRenderTests.Render(model).GetAwaiter().GetResult();
        Assert.Contains(">RK<", html.Replace(" ", ""));
        Assert.Contains("higgs-profile-name mb-0\">Ramesh Kumar", html);
        Assert.Contains("Chennai", html);
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(html, "class=\"higgs-detail-row\"").Count);
        Assert.Equal("?", Higgs.Blazor.Components.Controls.HiggsProfileHeader.Initials(null));
    }

    [Fact]
    public void The_greeting_takes_the_page_title_s_place()
    {
        var (_, html) = Build();
        Assert.Contains("Hi, Ramesh Kumar", html);
        Assert.Contains("Field Partner", html);
        Assert.DoesNotContain("snapshot v12", html);
    }

    [Fact]
    public void A_missing_name_shows_the_placeholder()
    {
        var (model, html) = Build(Home.Replace("\"Ramesh Kumar\"", "\"\""));
        Assert.Contains("Hi, there", html);
        // Only the greeting uses it: the value itself still reads as missing, as on every other section type.
        Assert.Equal("\u2014", model.Sections[0].Cells[0].Value!.Text);
    }

    [Fact]
    public void The_highlight_reads_as_a_fraction_with_a_ring()
    {
        var (_, html) = Build();
        Assert.Contains("higgs-highlight", html);
        Assert.Matches(@"higgs-highlight-number"">1</span>\s*<span class=""higgs-highlight-number""> / 3</span>\s*<span class=""higgs-highlight-unit"">Tasks", html);
        Assert.Contains("aria-valuenow=\"33\"", html);
    }

    [Fact]
    public void Tiles_carry_their_icon_and_a_tile_without_a_page_is_disabled()
    {
        var (model, html) = Build();
        var tiles = model.Sections[2].Cells.Select(c => c.Value!).ToList();
        Assert.Equal("fas fa-tasks", tiles[0].Icon);
        Assert.Equal("/app/tasks", tiles[0].Href);
        Assert.Null(tiles[1].Href);
        Assert.Contains("higgs-action-tile-disabled", html);
    }

    [Theory]
    [InlineData("{todayProgress.total} today", "3 today")]
    [InlineData("{missing} added", null)]
    public void A_tile_note_is_filled_from_the_record(string template, string? expected)
    {
        using var doc = JsonDocument.Parse(Home);
        Assert.Equal(expected, RuntimePageBuilder.FillNote(template, doc.RootElement));
    }

    [Fact]
    public void Cards_show_each_task_with_its_status_badge_and_no_refresh()
    {
        var (model, html) = Build();
        var section = model.Sections[3];
        Assert.False(section.Refreshable);
        Assert.Equal("/app/tasks", section.LinkHref);
        Assert.Equal("View all", section.LinkLabel);
        Assert.Equal(new[] { "success", "warning" }, section.Items.Select(i => i.Single(c => c.Value!.Label == "Status").Value!.Tone));
        Assert.Contains("higgs-status-badge higgs-tone-success", html);
        Assert.Contains("higgs-status-badge higgs-tone-warning", html);
        Assert.Contains("Sunshine Heights", html);
        Assert.DoesNotContain(">Refresh<", html);
    }

    [Theory]
    [InlineData("pending", "warning")]
    [InlineData("Unknown", null)]
    public void A_status_takes_the_style_of_its_option_in_any_case(string status, string? tone)
    {
        var f = new FieldDto { FieldId = 1, Name = "Status", FieldType = "Label", OptionsJson = """[{"Text":"Pending","Value":"Pending","Style":"warning"}]""", IsVisible = true, IsActive = true }.ToHiggsField(1);
        using var doc = JsonDocument.Parse($"\"{status}\"");
        Assert.Equal(tone, RuntimePageBuilder.ToneOf(f, doc.RootElement));
    }

    [Fact]
    public void A_tile_takes_its_trend_from_the_field_s_own_optionsJson_through_the_page_builder()
    {
        using var doc = JsonDocument.Parse("""{"counts":{"fieldPartnerCount":9},"fieldPartnerTrend":{"direction":"up","change":7}}""");
        var page = new PageDto { Name = "Admin", Route = "admin/dashboard", Sections = new() {
            Section(1, "Partners", 7, null,
                Field(11, "Field Partners", "FieldPartnersTile", "Button", placeholder: "fas fa-motorcycle", value: "field-partners",
                      options: """{"trend":"fieldPartnerTrend.direction","trendText":"fieldPartnerTrend.change"}""").Tip("{counts.fieldPartnerCount}"),
                Field(12, "Brands", "BrandsTile", "Button", value: "brands").Tip("{counts.fieldPartnerCount}")) } };
        var feature = new FeatureDto { Name = "Admin", Pages = new() { page } };
        var model = RuntimePageBuilder.Build(new RuntimePageRef(feature, page), "12", "Mobile",
            new Dictionary<long, RuntimeSectionData> { [1] = new(false, doc.RootElement.Clone()) }, canEdit: false);
        var tiles = model.Sections[0].Cells.Select(c => c.Value!).ToList();
        Assert.Equal(("up", "+7"), (tiles[0].Trend, tiles[0].TrendText));
        Assert.Null(tiles[1].Trend);
        var html = RuntimePageRenderTests.Render(model).GetAwaiter().GetResult();
        Assert.Contains("higgs-trend-up", html);
    }
}

internal static class FieldDtoTip
{
    public static FieldDto Tip(this FieldDto f, string tooltip) { f.Tooltip = tooltip; return f; }
}
