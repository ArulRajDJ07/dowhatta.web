using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Common;
using Higgs.Blazor.Components.Controls;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>The Heatmap section type: a list of days (date, count, words) drawn as month calendars, shaded by count.</summary>
public class RuntimeHeatmapTests
{
    private static FieldDto Field(long id, string name, string entity)
        => new() { FieldId = id, Name = name, EntityFieldName = entity, FieldType = "Label", IsVisible = true, IsActive = true, IsReadOnly = true, Row = 1, DisplayOrder = (int)id, Width = 12 };

    private static (HiggsDynamicPageModel Model, string Html) Build(string rows, string? title = "Heatmap calendar")
    {
        using var doc = JsonDocument.Parse(rows);
        var page = new PageDto { Name = "Forecast", Route = "forecast", Sections = new() {
            new SectionDto { SectionId = 1, Name = title, LayoutTemplate = 10, IsVisible = true,
                WorkflowJson = """{"list":{"refresh":false}}""",
                Fields = new() { Field(1, "Date", "date"), Field(2, "Bookings", "bookings"), Field(3, "Words", "label") } } } };
        var model = RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto { Name = "Forecast", Pages = new() { page } }, page), "1", "Mobile",
            new Dictionary<long, RuntimeSectionData> { [1] = new(true, doc.RootElement.Clone()) }, canEdit: false);
        return (model, RuntimePageRenderTests.Render(model).GetAwaiter().GetResult());
    }

    // December 2026 starts on a Tuesday.
    private const string December = """
        [{"date":"2026-12-01","bookings":0,"label":"No bookings"},{"date":"2026-12-02","bookings":1,"label":"1 booking"},
         {"date":"2026-12-03","bookings":2,"label":"2 bookings"},{"date":"2026-12-04","bookings":4,"label":"4 bookings"},
         {"date":"2027-01-01","bookings":0,"label":"No bookings"}]
        """;

    [Fact]
    public void Rows_become_month_calendars_with_the_busiest_day_darkest_and_one_booking_still_visible()
    {
        var (model, html) = Build(December);
        Assert.Equal(HiggsSectionTemplate.Heatmap, model.Sections[0].Template);
        Assert.Contains("December 2026", html);
        Assert.Contains("January 2027", html);
        Assert.Contains("higgs-heat higgs-heat-1\"", html);   // 1 of max 4
        Assert.Contains("higgs-heat higgs-heat-2\"", html);   // 2 of max 4
        Assert.Contains("higgs-heat higgs-heat-4\"", html);   // 4 of max 4
        Assert.Contains("title=\"4 Dec: 4 bookings\"", html);
        Assert.Contains("Fewer", html);
        Assert.Contains("More", html);
    }

    [Fact]
    public void The_first_of_the_month_sits_under_its_weekday_with_Monday_first()
    {
        Assert.Equal(1, HiggsHeatmap.LeadingBlanks(new DateTime(2026, 12, 1)));   // Tuesday
        Assert.Equal(0, HiggsHeatmap.LeadingBlanks(new DateTime(2026, 6, 1)));    // Monday
        Assert.Equal(6, HiggsHeatmap.LeadingBlanks(new DateTime(2026, 11, 1)));   // Sunday
    }

    [Theory]
    [InlineData(0, 4, 0)]
    [InlineData(1, 4, 1)]
    [InlineData(1, 100, 1)]
    [InlineData(2, 4, 2)]
    [InlineData(3, 4, 3)]
    [InlineData(4, 4, 4)]
    [InlineData(5, 0, 0)]
    public void Shade_is_zero_only_for_none_and_four_only_for_the_busiest(int count, int max, int level)
        => Assert.Equal(level, HiggsHeatmap.Shade(count, max));

    [Fact]
    public void A_day_without_words_is_named_from_its_count_and_rows_that_do_not_parse_are_left_out()
    {
        var (_, html) = Build("""[{"date":"2026-12-02","bookings":1},{"date":"not a date","bookings":3},{"date":"2026-12-03","bookings":"x"}]""");
        Assert.Contains("title=\"2 Dec: 1 booking\"", html);
        Assert.DoesNotContain("3 bookings", html);
        Assert.Single(HiggsHeatmap.ParseRows(new[] { new string?[] { "2026-12-02", "1,000" }, new string?[] { "2026-12-03", "-1" } }));
    }

    [Fact]
    public void An_empty_list_says_so_instead_of_drawing_an_empty_calendar()
    {
        var (_, html) = Build("[]");
        Assert.DoesNotContain("higgs-heatmap", html);
        Assert.Contains("No", html);
    }
}
