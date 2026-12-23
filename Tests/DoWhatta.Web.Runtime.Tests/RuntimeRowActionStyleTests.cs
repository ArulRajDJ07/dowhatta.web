using System.Text.Json;
using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Row buttons can be drawn green ("success") or red ("danger"), e.g. Approve and Reject on a list of partners.</summary>
public class RuntimeRowActionStyleTests
{
    private const string Approvals = """
        {"events":{"OnLoad":[{"action":"callApi","url":"/api/product/fieldpartner/pending","bindAs":"list"}]},
         "rowActions":[
           {"key":"approve","label":"Approve","httpMethod":"PATCH","url":"/api/product/fieldpartner/{{Row.id}}/approval","body":{"status":"Approved"},"style":"success"},
           {"key":"reject","label":"Reject","httpMethod":"PATCH","url":"/api/product/fieldpartner/{{Row.id}}/approval","body":{"status":"Rejected"},"style":"DANGER","confirm":"Reject this partner?"},
           {"key":"note","label":"Note","httpMethod":"POST","url":"/api/product/fieldpartner/{{Row.id}}/note","style":"purple"},
           {"key":"plain","label":"Plain","httpMethod":"POST","url":"/api/product/fieldpartner/{{Row.id}}/x"}]}
        """;

    [Fact]
    public void Each_row_button_keeps_its_style()
    {
        var rules = RuntimeListRules.Parse(Approvals);
        var row = JsonDocument.Parse("""{"id":7,"name":null,"phone":"x"}""").RootElement.Clone();
        var actions = rules.ActionsFor(row, RuntimeTemplateValues.For("/app/admin/dashboard", "u-1", DateTimeOffset.UtcNow));

        Assert.Equal(new[] { "approve", "reject", "note", "plain" }, actions.Select(a => a.Key));
        Assert.Equal("success", actions[0].Style);
        Assert.Equal("danger", actions[1].Style);       // case doesn't matter
        Assert.Null(actions[2].Style);                  // an unknown style is the usual button
        Assert.Null(actions[3].Style);
        Assert.Equal("/api/product/fieldpartner/7/approval", actions[0].Url);
        Assert.Equal("Reject this partner?", actions[1].Confirm);
    }
}
