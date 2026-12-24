using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Components.Controls;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>A form filled one section at a time ({"form":{"steps":true}}), and the counter for Stepper fields.</summary>
public class RuntimeFormStepsTests
{
    [Theory]
    [InlineData("""{"form":{"steps":true}}""", true)]
    [InlineData("""{"form":{"steps":false}}""", false)]
    [InlineData("""{"screen":{"kind":"mobile"}}""", false)]
    [InlineData(null, false)]
    [InlineData("not json", false)]
    public void Steps_are_read_from_the_page_workflow(string? workflow, bool expected)
        => Assert.Equal(expected, RuntimePageBuilder.FormSteps(workflow));

    [Theory]
    [InlineData(-1, 0, null, 0)]
    [InlineData(5, 0, null, 5)]
    [InlineData(12, 0, 10, 10)]
    public void The_counter_stays_within_its_limits(int value, int min, int? max, int expected)
        => Assert.Equal(expected, HiggsCounter.Clamp(value, min, max));

    private static HiggsDynamicSection Form(long id, string title, string field) => new()
    {
        SectionId = id, Title = title,
        Cells = new() { new HiggsDynamicCell { Row = 1, Width = 12, Field = new HiggsField { FieldName = field, DisplayName = field, FieldType = HiggsFieldType.TextBox } } },
    };

    [Fact]
    public async Task A_stepped_form_shows_the_steps_the_first_section_and_continue()
    {
        var model = new HiggsDynamicPageModel { Title = "Add Apartment", Stepped = true, Sections = new() { Form(1, "Basic info", "Name"), Form(2, "Contact", "Phone") } };
        var html = await RuntimePageRenderTests.Render(model);
        Assert.Contains("class=\"higgs-steps\"", html);
        Assert.Contains("higgs-step higgs-step-current", html);
        Assert.Contains(">Continue<", html);
        Assert.DoesNotContain(">Save<", html);
        Assert.DoesNotContain("Phone", html);
    }

    [Fact]
    public async Task A_form_without_steps_shows_every_section_and_save()
    {
        var model = new HiggsDynamicPageModel { Title = "Add Apartment", Sections = new() { Form(1, "Basic info", "Name"), Form(2, "Contact", "Phone") } };
        var html = await RuntimePageRenderTests.Render(model);
        Assert.DoesNotContain("class=\"higgs-steps\"", html);
        Assert.Contains("Phone", html);
        Assert.Contains(">Save<", html);
    }
}
