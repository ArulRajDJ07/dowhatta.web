using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Who the side menu says is signed in: a name, else the role, never a bare mobile number.</summary>
public class RuntimeWhoTests
{
    private static readonly (string, string)[] Roles = { ("Admin", "Admin"), ("FieldPartner", "Field Partner"), ("BrandPartner", "Brand Partner") };

    [Theory]
    [InlineData("0000000000", true)]
    [InlineData("+00 000 000000", true)]
    [InlineData("(000) 000-0000", true)]
    [InlineData("Asha Rao", false)]
    [InlineData("asha@example.com", false)]
    [InlineData("12345", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Phone_numbers_are_recognised(string? text, bool expected) => Assert.Equal(expected, RuntimeWho.LooksLikePhoneNumber(text));

    [Fact]
    public void Saved_name_wins() =>
        Assert.Equal("Asha Rao", RuntimeWho.Title("Asha Rao", "0000000000", new[] { "2", "FieldPartner" }, Roles));

    [Fact]
    public void Email_is_kept_as_a_name() =>
        Assert.Equal("asha@example.com", RuntimeWho.Title(null, "asha@example.com", new[] { "1", "Admin" }, Roles));

    [Fact]
    public void Mobile_number_falls_back_to_the_role_and_skips_the_numeric_role_id() =>
        Assert.Equal("Field Partner", RuntimeWho.Title(null, "0000000000", new[] { "2", "FieldPartner" }, Roles));

    [Fact]
    public void No_name_and_no_role_is_empty() =>
        Assert.Equal("", RuntimeWho.Title(null, "0000000000", Array.Empty<string>(), Roles));
}
