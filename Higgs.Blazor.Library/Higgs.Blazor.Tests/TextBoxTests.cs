using Bunit;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Components.Controls;
using Xunit;

namespace Higgs.Blazor.Tests;

public class TextBoxTests : BunitContext
{
    [Fact]
    public void Label_points_at_the_input_and_id_is_stable_across_renders()
    {
        var field = new HiggsField { PageFieldId = 7, FieldName = "Name", FieldType = HiggsFieldType.TextBox };
        var cut = Render<HiggsTexBox>(p => p.Add(x => x.Field, field));

        var id = cut.Find("input").GetAttribute("id");
        Assert.False(string.IsNullOrEmpty(id));
        Assert.Equal(id, cut.Find("label").GetAttribute("for"));

        cut.Render();
        Assert.Equal(id, cut.Find("input").GetAttribute("id"));
    }

    [Fact]
    public void Validation_rules_with_json_booleans_and_numbers_are_applied()
    {
        var field = new HiggsField
        {
            FieldName = "Name",
            FieldType = HiggsFieldType.TextBox,
            ValidationRulesJson = "{\"required\": true, \"maxLength\": 50, \"pattern\": \"[A-Z]+\"}"
        };
        var cut = Render<HiggsTexBox>(p => p.Add(x => x.Field, field));

        var input = cut.Find("input");
        Assert.True(input.HasAttribute("required"));
        Assert.Equal("50", input.GetAttribute("maxlength"));
        Assert.Equal("[A-Z]+", input.GetAttribute("pattern"));
    }
}
