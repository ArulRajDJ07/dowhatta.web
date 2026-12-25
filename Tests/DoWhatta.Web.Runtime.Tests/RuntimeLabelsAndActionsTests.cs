using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Fixed label text on a loaded record, "list.untitledText" for blank card titles, and hideWhen with several values.</summary>
public class RuntimeLabelsAndActionsTests
{
    private static HiggsDynamicPageModel Build(SectionDto section, string json, bool list)
    {
        var page = new PageDto { Name = "Page", Route = "page", Sections = new() { section } };
        using var doc = JsonDocument.Parse(json);
        var data = new Dictionary<long, RuntimeSectionData> { [section.SectionId] = new(list, doc.RootElement.Clone()) };
        return RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto { Name = "Feature", Pages = new() { page } }, page), "2", "Mobile", data, canEdit: true);
    }

    private static FieldDto F(long id, string name, string entity, string type, string? value = null) =>
        new() { FieldId = id, Name = name, EntityFieldName = entity, FieldType = type, Value = value, IsVisible = true, IsActive = true, IsReadOnly = true, Row = (int)id, DisplayOrder = (int)id, Width = 12 };

    [Fact]
    public void A_label_keeps_its_own_text_when_the_record_has_no_value_of_that_name()
    {
        var section = new SectionDto
        {
            SectionId = 1, Name = "Location sharing", IsVisible = true, DisplayOrder = 1,
            Fields = new() { F(1, "What is shared", "About", "Label", "Your position, only while a task is in progress."), F(2, "Status", "Status", "Label", "Fallback"), F(3, "Empty", "Empty", "Label") },
        };
        var cells = Build(section, """{"status":"Sharing","consented":true}""", list: false).Sections[0].Cells;
        Assert.Equal("Your position, only while a task is in progress.", cells[0].Value!.Text);
        Assert.Equal("Sharing", cells[1].Value!.Text);              // the record's value wins
        Assert.Equal(RuntimeDisplayFormat.Empty, cells[2].Value!.Text); // no text of its own: the dash, as before
    }

    [Fact]
    public async Task A_blank_card_title_shows_the_untitled_text_only_when_the_metadata_gives_one()
    {
        SectionDto Partners(string workflow) => new()
        {
            SectionId = 2, Name = "Partners", LayoutTemplate = 8, IsVisible = true, DisplayOrder = 1, WorkflowJson = workflow,
            Fields = new() { F(1, "Name", "FullName", "TextBox"), F(2, "City", "City", "TextBox") },
        };
        const string rows = """[{"fullName":"","city":"Madurai"},{"fullName":"Meena Iyer","city":"Pune"}]""";

        var with = Build(Partners("""{"list":{"untitledText":"Name not added yet"}}"""), rows, list: true);
        Assert.Equal("Name not added yet", with.Sections[0].UntitledText);
        var html = await RuntimePageRenderTests.Render(with);
        Assert.Contains("Name not added yet", html);
        Assert.Contains("Meena Iyer", html);

        var without = Build(Partners("""{"list":{}}"""), rows, list: true);
        Assert.Null(without.Sections[0].UntitledText);
        Assert.DoesNotContain("Name not added yet", await RuntimePageRenderTests.Render(without));
    }

    [Fact]
    public void HideWhen_takes_one_value_or_a_list()
    {
        var rules = RuntimeListRules.Parse("""
            {"rowActions":[
              {"key":"start","label":"Start","httpMethod":"PATCH","url":"/api/t/{{Row.id}}/status","body":{"status":"In Progress"},"hideWhen":{"status":["In Progress","Check-in","Completed"]}},
              {"key":"done","label":"Mark done","httpMethod":"PATCH","url":"/api/t/{{Row.id}}/status","body":{"status":"Completed"},"hideWhen":{"status":"Completed"}}]}
            """);
        string[] Labels(string row) => rules.ActionsFor(JsonDocument.Parse(row).RootElement.Clone(), RuntimeTemplateValues.For(null, null, DateTimeOffset.UtcNow)).Select(a => a.Label).ToArray();
        Assert.Equal(new[] { "Start", "Mark done" }, Labels("""{"id":1,"status":"Pending"}"""));
        Assert.Equal(new[] { "Mark done" }, Labels("""{"id":1,"status":"check-in"}"""));
        Assert.Empty(Labels("""{"id":1,"status":"Completed"}"""));
        Assert.Equal(new[] { "Start", "Mark done" }, Labels("""{"id":1}"""));   // no status: nothing to hide on
    }
}
