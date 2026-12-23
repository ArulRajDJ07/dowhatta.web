using System.Text.Json;
using DoWhatta.WorkflowEngine;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>The rule checker (Stage 7.3).</summary>
public class RuleEvaluatorTests
{
    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();

    private static Dictionary<string, object?> Scopes(string result = """{"isNewUser":true,"roleKey":"FieldPartner","token":"t","count":3}""") => new()
    {
        ["Result"] = Parse(result),
        ["Runtime"] = Parse("""{"landingRoute":"home/field-partner"}"""),
        ["Session"] = new Dictionary<string, object?> { ["RoleKey"] = "FieldPartner", ["PhoneNumber"] = "9990000001" },
        ["Fields"] = new Dictionary<string, object?> { ["Status"] = "Completed", ["Amount"] = 1500m, ["Agree"] = true, ["Notes"] = "" },
        ["Product"] = Parse("""{"productId":4}"""),
    };

    private static bool Eval(string rule, Dictionary<string, object?>? scopes = null) => new RuleEvaluator().EvaluateBoolean(rule, scopes ?? Scopes());

    // Every "when" in docs/konnet/v5/01-konnet-v5-metadata.sql (the SQL's '' is one quote in the stored JSON).
    [Theory]
    [InlineData("true", """{"isNewUser":false}""", true)]
    [InlineData("{{Result.isNewUser}} == true && {{Result.roleKey}} == 'FieldPartner'", """{"isNewUser":true,"roleKey":"FieldPartner"}""", true)]
    [InlineData("{{Result.isNewUser}} == true && {{Result.roleKey}} == 'FieldPartner'", """{"isNewUser":false,"roleKey":"FieldPartner"}""", false)]
    [InlineData("{{Result.isNewUser}} == true && {{Result.roleKey}} == 'FieldPartner'", """{"isNewUser":true,"roleKey":"ApartmentPartner"}""", false)]
    [InlineData("{{Result.isNewUser}} == true && {{Result.roleKey}} == 'FieldPartner'", """{"isNewUser":"true","roleKey":"fieldpartner"}""", true)]
    [InlineData("{{Result.isNewUser}} == true && {{Result.roleKey}} == 'FieldPartner'", "{}", false)]
    public void Seed_route_rules(string rule, string result, bool expected) => Assert.Equal(expected, Eval(rule, Scopes(result)));

    [Theory]
    [InlineData("Result.count > 2", true)]
    [InlineData("Result.count >= 4", false)]
    [InlineData("{{Result.count}} < '10'", true)]                 // numbers compare as numbers
    [InlineData("Fields.Amount == 1500", true)]
    [InlineData("Fields.Amount != 1500.0", false)]
    [InlineData("Fields.Status == \"Completed\" or Fields.Status == 'Pending'", true)]
    [InlineData("not (Fields.Status == 'Completed')", false)]
    [InlineData("!Fields.Agree", false)]
    [InlineData("Fields.Agree and Session.RoleKey == 'FieldPartner'", true)]
    [InlineData("Fields.Notes", false)]                            // "" is false on its own
    [InlineData("Fields.Notes == null", true)]                     // and counts as empty
    [InlineData("Fields.Missing == null", true)]
    [InlineData("Fields.Missing", false)]
    [InlineData("Fields.Missing > 3", false)]                      // nothing to compare: false
    [InlineData("Product.productId = 4", true)]                    // a single = means equals
    [InlineData("'2026-12-23' > '2026-12-01'", true)]
    [InlineData("'it''s' == \"it's\"", true)]
    [InlineData("true || false && false", true)]                   // and binds tighter than or
    [InlineData("(true || false) && false", false)]
    [InlineData("-1 < 0", true)]
    public void Operators(string rule, bool expected) => Assert.Equal(expected, Eval(rule));

    [Theory]
    [InlineData("{{Result.isNewUser")]
    [InlineData("Result.count >")]
    [InlineData("(true")]
    [InlineData("true false")]
    [InlineData("'open")]
    [InlineData("isNewUser == true")]                             // a value needs its scope
    [InlineData("Result.count; drop")]
    [InlineData("System.IO.File.Delete('x')")]                     // method calls aren't a thing
    public void Rules_that_cant_be_read_are_false_and_say_why(string rule)
    {
        Assert.False(Eval(rule));
        Assert.False(RuleEvaluator.TryEvaluate(rule, Scopes(), out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void An_empty_rule_holds() => Assert.True(Eval("  "));

    [Theory]
    [InlineData("{{Runtime.landingRoute}}", "home/field-partner")]
    [InlineData("tasks/{{ Result.count }}?by={{Session.phoneNumber}}", "tasks/3?by=9990000001")]
    [InlineData("{{Result.isNewUser}}", "true")]
    [InlineData("{{Result.nothing}}x", "x")]
    [InlineData("plain", "plain")]
    [InlineData("half {{open", "half {{open")]
    public void Templates(string text, string expected) => Assert.Equal(expected, RuleEvaluator.Fill(text, Scopes()));

    [Fact]
    public void Dotted_paths_read_nested_values_and_objects_are_not_reflected()
    {
        var scopes = new Dictionary<string, object?> { ["Result"] = Parse("""{"user":{"id":"u-1"}}"""), ["Obj"] = new Uri("https://x.example") };
        Assert.Equal("u-1", RuleEvaluator.Resolve("Result.user.id", scopes));
        Assert.Null(RuleEvaluator.Resolve("Obj.Host", scopes));
    }
}
