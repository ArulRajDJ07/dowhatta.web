using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>The "screen" a sign-up page's workflow names, and the cards it draws from field metadata.</summary>
public class RuntimeScreenTests
{
    [Fact]
    public void A_workflow_with_a_screen_is_read()
    {
        var s = RuntimeScreen.Parse("""
            {"stage":"Register","screen":{"kind":"slides","start":true,"header":{"FieldPartner":"Field Partner Registration","*":"Registration"},
             "slides":[{"title":"Welcome to","highlight":"KONNET","description":"Hi","image":"a.jpg","buttonText":"Next"}],
             "resend":{"seconds":45,"url":"/api/platform/onboarding/otp/send","payload":{"phoneNumber":"{{Session.Phone}}"}}}}
            """)!;
        Assert.Equal("slides", s.Kind);
        Assert.True(s.Start);
        Assert.True(s.Back);
        Assert.Equal("Field Partner Registration", s.HeaderFor("FieldPartner"));
        Assert.Equal("Registration", s.HeaderFor("BrandPartner"));
        Assert.Equal("KONNET", Assert.Single(s.Slides).Highlight);
        Assert.Equal(45, s.Resend!.Seconds);
        Assert.Equal("POST", s.Resend.Method);
        var body = RuntimeScreen.FillPayload(s.Resend.Payload, new Dictionary<string, string?> { ["Phone"] = "123" });
        Assert.Equal("123", body["phoneNumber"]);
    }

    [Fact]
    public void A_text_screen_is_read_like_the_others()
    {
        var s = RuntimeScreen.Parse("""
            {"stage":"onboarding","screen":{"kind":"text","header":"Registration","title":"What should we call you?","submitText":"Next","step":3,"steps":7}}
            """)!;
        Assert.Equal("text", s.Kind);
        Assert.Equal(3, s.Step);
        Assert.Equal(7, s.Steps);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{\"stage\":\"Register\"}")]
    [InlineData("{\"screen\":{\"kind\":\"unknown\"}}")]
    [InlineData("not json")]
    public void Without_a_known_screen_the_page_draws_as_a_form(string? json) => Assert.Null(RuntimeScreen.Parse(json));

    [Fact]
    public void Text_is_encoded_and_the_highlight_goes_on_its_own_line()
    {
        Assert.Equal("Welcome &lt;b&gt;to<br/>here<br/><span class='brand-name'>KONNET &amp; Co</span>",
            RuntimeScreen.Markup("Welcome <b>to\nhere", "KONNET & Co"));
        Assert.Equal("Plain", RuntimeScreen.Markup("Plain"));
    }

    [Fact]
    public void Session_values_fill_screen_text()
        => Assert.Equal("Sent to 99", RuntimeScreen.Fill("Sent to {{Session.Phone}}", new Dictionary<string, string?> { ["Phone"] = "99" }));

    private static HiggsField Field(string? metadataOptions, string? options = null) => new()
    {
        DisplayName = "Vehicle",
        OptionsJson = options,
        Parameters = metadataOptions == null ? new() : new() { [RuntimeFieldMapper.MetadataOptionsKey] = metadataOptions },
    };

    [Fact]
    public void Choice_cards_keep_description_icon_and_free_text()
    {
        var c = RuntimeScreen.ChoicesFor(Field("""
            [{"value":"Bike","text":"Bike","description":"Driving license required","icon":"fa fa-motorcycle"},
             {"id":"Other","name":"Other","freeText":true,"placeholder":"Enter your city"},"Plain",{"text":"no value"}]
            """));
        Assert.Equal(3, c.Count);
        Assert.Equal("fa fa-motorcycle", c[0].Icon);
        Assert.Equal("Driving license required", c[0].Description);
        Assert.True(c[1].FreeText);
        Assert.Equal("Enter your city", c[1].Placeholder);
        Assert.Equal("Plain", c[2].Text);
    }

    [Fact]
    public void Choice_cards_fall_back_to_the_mapped_options()
    {
        var c = RuntimeScreen.ChoicesFor(Field(null, "[{\"Value\":\"A\",\"Text\":\"Alpha\"}]"));
        Assert.Equal("Alpha", Assert.Single(c).Text);
    }

    [Fact]
    public void A_file_field_becomes_a_document_card()
    {
        var d = RuntimeScreen.DocumentFor(Field("{\"icon\":\"fa fa-id-card\",\"accept\":\"image/*,.pdf\",\"hint\":\"PAN card required\"}"));
        Assert.Equal("fa fa-id-card", d.Icon);
        Assert.Equal("image/*,.pdf", d.Accept);
        Assert.Equal("PAN card required", d.Hint);
        Assert.Null(RuntimeScreen.DocumentFor(Field(null)).Icon);
    }
}
