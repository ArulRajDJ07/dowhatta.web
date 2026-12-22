using System.Text.Json;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>How loaded values read on a page (5.8). Times are shown in India Standard Time unless configured.</summary>
public class RuntimeDisplayFormatTests
{
    private static string Show(HiggsFieldType type, string json, string? options = null)
        => RuntimeDisplayFormat.Format(new HiggsField { FieldType = type, OptionsJson = options }, JsonDocument.Parse(json).RootElement.Clone());

    [Theory]
    [InlineData("150000", "₹1,50,000")]
    [InlineData("1500.5", "₹1,500.50")]
    [InlineData("\"2500\"", "₹2,500")]
    public void Currency_is_rupees_in_indian_grouping(string json, string shown) => Assert.Equal(shown, Show(HiggsFieldType.Currency, json));

    [Fact]
    public void Numbers_and_percentages_read_naturally()
    {
        Assert.Equal("12,34,567", Show(HiggsFieldType.Number, "1234567"));
        Assert.Equal("2.5", Show(HiggsFieldType.Number, "2.50"));
        Assert.Equal("12.5%", Show(HiggsFieldType.Percentage, "12.5"));
    }

    [Fact]
    public void Utc_times_are_shown_in_the_display_zone()
    {
        Assert.Equal("24 Dec 2026, 3:30 PM", Show(HiggsFieldType.DateTime, "\"2026-12-24T10:00:00Z\""));
        Assert.Equal("24 Dec 2026, 3:30 PM", Show(HiggsFieldType.DateTime, "\"2026-12-24T10:00:00\"")); // no zone: UTC
        Assert.Equal("25 Dec 2026", Show(HiggsFieldType.Date, "\"2026-12-24T20:00:00Z\""));           // already the 25th in India
        Assert.Equal("24 Dec 2026", Show(HiggsFieldType.Date, "\"2026-12-24\""));
        Assert.Equal("10:00 PM", Show(HiggsFieldType.Time, "\"22:00\""));
    }

    [Fact]
    public void Choices_show_their_labels()
    {
        const string options = """[{"Text":"Stall / Booth","Value":"stall"},{"Text":"Weekend Event","Value":"weekend"}]""";
        Assert.Equal("Stall / Booth", Show(HiggsFieldType.DropDown, "\"stall\"", options));
        Assert.Equal("Stall / Booth, Weekend Event", Show(HiggsFieldType.CheckBoxMultiSelect, """["stall","weekend"]""", options));
        Assert.Equal("Stall / Booth, Weekend Event", Show(HiggsFieldType.MultiSelect, "\"stall,weekend\"", options));
        Assert.Equal("other", Show(HiggsFieldType.RadioButton, "\"other\"", options)); // unknown values stay as they are
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"\"")]
    [InlineData("\"  \"")]
    [InlineData("[]")]
    public void Empty_values_show_a_dash(string json) => Assert.Equal("—", Show(HiggsFieldType.TextBox, json));

    [Fact]
    public void Switches_and_yes_no()
    {
        Assert.Equal("On", Show(HiggsFieldType.ToggleSwitch, "true"));
        Assert.Equal("No", Show(HiggsFieldType.Boolean, "false"));
    }

    [Fact]
    public void Wrongly_typed_values_show_as_they_are()
    {
        Assert.Equal("soon", Show(HiggsFieldType.Date, "\"soon\""));
        Assert.Equal("lots", Show(HiggsFieldType.Currency, "\"lots\""));
    }
}
