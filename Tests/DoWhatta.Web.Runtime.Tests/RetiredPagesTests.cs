using DoWhatta.Web.Platform.Service.Runtime;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

public class RetiredPagesTests
{
    private static RetiredPages With(bool enabled, string product = "KonnectIN") => new(new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{RetiredPages.Section}:{product}:Enabled"] = enabled.ToString(),
            [$"{RetiredPages.Section}:{product}:Map:/home"] = "",
            [$"{RetiredPages.Section}:{product}:Map:/my-tasks"] = "tasks",
            [$"{RetiredPages.Section}:{product}:Map:add-apartment"] = "/apartments/add/",
        })
        .Build());

    [Theory]
    [InlineData("home", "/app")]                       // "" = the user's landing page
    [InlineData("/home", "/app")]
    [InlineData("Home/?tab=1", "/app")]
    [InlineData("my-tasks", "/app/tasks")]
    [InlineData("add-apartment", "/app/apartments/add")]  // keys and routes with or without slashes
    [InlineData("booking", null)]                         // not mapped: stays
    [InlineData("", null)]                                // sign-in page never retired
    [InlineData("app/tasks", null)]
    public void Mapped_pages_go_to_their_app_page_when_enabled(string path, string? expected)
        => Assert.Equal(expected, With(true).RedirectFor("KonnectIN", path));

    [Fact]
    public void Nothing_moves_when_switched_off()
        => Assert.Null(With(false).RedirectFor("KonnectIN", "home"));

    [Fact]
    public void Each_product_has_its_own_switch()
        => Assert.Null(With(true, "KonnectIN").RedirectFor("Studio", "home"));

    [Fact]
    public void No_configuration_means_no_change()
        => Assert.Null(new RetiredPages(new ConfigurationBuilder().Build()).RedirectFor("KonnectIN", "home"));
}
