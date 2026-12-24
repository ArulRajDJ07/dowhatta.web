using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>A section's place on the page from its workflowJson ("section": cssClass, width, rows).</summary>
public class RuntimeSectionLayoutTests
{
    [Theory]
    [InlineData(null, null, false, 1)]
    [InlineData("", null, false, 1)]
    [InlineData("not json", null, false, 1)]
    [InlineData("{\"list\":{\"search\":true}}", null, false, 1)]
    [InlineData("{\"section\":{\"cssClass\":\"konnet-admin konnet-panel\"}}", "konnet-admin konnet-panel", false, 1)]
    [InlineData("{\"section\":{\"cssClass\":\"ok bad\\\"><script x\"}}", "ok x", false, 1)]
    [InlineData("{\"section\":{\"width\":\"half\"}}", null, true, 1)]
    [InlineData("{\"section\":{\"width\":\"HALF\",\"rows\":2}}", null, true, 2)]
    [InlineData("{\"section\":{\"width\":\"half\",\"rows\":99}}", null, true, 6)]
    [InlineData("{\"section\":{\"width\":\"full\",\"rows\":3}}", null, false, 1)]
    [InlineData("{\"section\":\"half\"}", null, false, 1)]
    public void Reads_the_section_layout(string? json, string? css, bool half, int rows)
    {
        var (c, h, r) = RuntimePageBuilder.SectionLayout(json);
        Assert.Equal(css, c);
        Assert.Equal(half, h);
        Assert.Equal(rows, r);
    }
}
