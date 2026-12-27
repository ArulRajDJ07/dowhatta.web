using Higgs.Blazor.Components.Platform.Mobile.Identity;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>The six code boxes take one input: a typed digit, a pasted code and an SMS autofill all end up as the same digits.</summary>
public class OtpCodeBoxTests
{
    [Theory]
    [InlineData("123456", "123456")]
    [InlineData("1", "1")]
    [InlineData("12 34 56", "123456")]       // separators are removed before the six are counted
    [InlineData("12-34-56", "123456")]
    [InlineData(" 123456", "123456")]
    [InlineData("12 34-56", "123456")]       // pasted with spaces or a dash
    [InlineData("Your code is 482913.", "482913")]
    [InlineData("1234567890", "123456")]     // never more than six
    [InlineData("abc", "")]
    [InlineData("١٢٣", "")]                  // other scripts' digits are not accepted
    [InlineData(null, "")]
    [InlineData("", "")]
    public void Only_up_to_six_ascii_digits_are_kept(string? typed, string expected) =>
        Assert.Equal(expected, HiggsOTPVerification.DigitsOnly(typed));
}
