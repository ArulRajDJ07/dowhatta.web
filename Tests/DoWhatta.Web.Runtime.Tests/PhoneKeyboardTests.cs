using Higgs.Blazor;
using Higgs.Blazor.Components.Controls;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Which keyboard a phone shows for a field: a number pad wherever only digits belong.</summary>
public class PhoneKeyboardTests
{
    private static string? Keyboard(HiggsFieldType type, string? pattern = null)
        => HiggsTexBox.KeyboardFor(type, pattern is null ? new Dictionary<string, object>() : new Dictionary<string, object> { ["pattern"] = pattern });

    [Theory]
    [InlineData(HiggsFieldType.Number)]
    [InlineData(HiggsFieldType.Currency)]
    [InlineData(HiggsFieldType.Percentage)]
    public void Numbers_get_a_number_pad_with_a_decimal_point(HiggsFieldType type) => Assert.Equal("decimal", Keyboard(type));

    [Theory]
    [InlineData(@"^\d{6}$")]
    [InlineData(@"[0-9]{4,8}")]
    [InlineData(@"\d+")]
    public void A_text_field_that_takes_only_digits_gets_a_number_pad(string pattern)
        => Assert.Equal("numeric", Keyboard(HiggsFieldType.MaskedInput, pattern));

    [Theory]
    [InlineData(null)]
    [InlineData(@"^[A-Z]{5}\d{4}[A-Z]$")]
    [InlineData(@"^\w+$")]
    public void Other_text_keeps_the_normal_keyboard(string? pattern) => Assert.Null(Keyboard(HiggsFieldType.TextBox, pattern));
}
