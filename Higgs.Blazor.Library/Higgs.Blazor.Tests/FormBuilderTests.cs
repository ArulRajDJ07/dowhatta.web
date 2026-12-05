using Bunit;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Builder;
using Higgs.Blazor.Components.Controls;
using Higgs.Blazor.Components.Platform.Mobile.Builder;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Higgs.Blazor.Tests;

public class FormBuilderTests : BunitContext
{
    private sealed class NoDataDispatcher : IHiggsDataDispatcher
    {
        public Task<IEnumerable<HiggsDataTemplate>> LoadDataAsync(HiggsField field, string? search = null)
            => Task.FromResult(Enumerable.Empty<HiggsDataTemplate>());
    }

    public FormBuilderTests()
    {
        Services.AddSingleton<IHiggsDataDispatcher, NoDataDispatcher>();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<HiggsFormBuilder<HiggsField>> RenderField(HiggsField field) =>
        Render<HiggsFormBuilder<HiggsField>>(p => p.Add(x => x.Field, field));

    [Theory]
    [InlineData(HiggsFieldType.Number, "number")]
    [InlineData(HiggsFieldType.Time, "time")]
    [InlineData(HiggsFieldType.Month, "month")]
    [InlineData(HiggsFieldType.Week, "week")]
    [InlineData(HiggsFieldType.Url, "url")]
    [InlineData(HiggsFieldType.Telephone, "tel")]
    [InlineData(HiggsFieldType.Search, "search")]
    [InlineData(HiggsFieldType.Color, "color")]
    [InlineData(HiggsFieldType.TextBox, "text")]
    [InlineData(HiggsFieldType.Email, "email")]
    public void Basic_input_types_render_an_input(HiggsFieldType type, string expectedInputType)
    {
        var cut = RenderField(new HiggsField { PageFieldId = 1, FieldName = "Amount", FieldType = type });

        var input = cut.Find("input");
        Assert.Equal(expectedInputType, input.GetAttribute("type"));
    }

    [Fact]
    public void Label_field_renders_its_value()
    {
        var cut = RenderField(new HiggsField { FieldName = "Heading", FieldType = HiggsFieldType.Label, Value = "Your details" });

        Assert.Contains("Your details", cut.Find("label").TextContent);
    }

    [Fact]
    public void Boolean_field_renders_the_toggle_switch()
    {
        var cut = RenderField(new HiggsField { FieldName = "Active", FieldType = HiggsFieldType.Boolean });

        Assert.NotEmpty(cut.FindComponents<HiggsToogleSwitch>());
    }
}
