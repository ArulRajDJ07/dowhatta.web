using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Components.Platform.Mobile;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

public class RuntimeLocationSharingTests
{
    [Fact]
    public void A_page_that_names_both_urls_turns_sharing_on_and_the_interval_has_a_floor()
    {
        var page = new PageDto { WorkflowJson = """{"locationSharing":{"statusUrl":"/api/x/me","reportUrl":"/api/x/me","everySeconds":5}}""" };
        Assert.Equal(new RuntimeLocationSharing("api/x/me", "api/x/me", RuntimeLocationSharing.MinSeconds), RuntimeLocationSharing.From(page));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{"events":{}}""")]
    [InlineData("""{"locationSharing":{"statusUrl":"/a"}}""")]
    public void Anything_else_means_no_sharing(string? json)
        => Assert.Null(RuntimeLocationSharing.From(new PageDto { WorkflowJson = json }));

    [Theory]
    [InlineData("12.9716,77.5946", true)]
    [InlineData(" 12.9716 , 77.5946 ", true)]
    [InlineData("0,0", false)]
    [InlineData("91,10", false)]
    [InlineData("12.9", false)]
    [InlineData("", false)]
    public void The_location_picker_reads_only_valid_positions(string text, bool valid)
        => Assert.Equal(valid, HiggsLocationPicker.TryParse(text, out _, out _));
}
