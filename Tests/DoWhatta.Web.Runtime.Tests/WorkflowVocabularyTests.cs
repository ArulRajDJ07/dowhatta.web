using System.Text.Json;
using DoWhatta.Web.Platform.Service.Runtime;
using DoWhatta.WorkflowEngine;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>One workflow vocabulary for Studio, the seeds and the web (Stage 7.2).</summary>
public class WorkflowVocabularyTests
{
    [Theory]
    [InlineData("callApi")]
    [InlineData("validatePage")]
    [InlineData("setValue")]
    [InlineData("save")]
    [InlineData("evaluateRouting")]
    [InlineData("reloadRuntimeContext")]
    [InlineData("navigate")]
    [InlineData("showMessage")]
    public void Every_v5_action_is_in_the_vocabulary_and_runs_on_app_pages(string name)
    {
        var info = WorkflowVocabulary.Find(name);
        Assert.NotNull(info);
        Assert.True(info!.RunsIn.HasFlag(WorkflowRunsIn.AppPages));
    }

    [Theory]
    [InlineData("Save", "save")]
    [InlineData("VALIDATEPAGE", "validatePage")]
    [InlineData("workflowjson", "saveworkflowconfig")]
    [InlineData("goTo", "navigate")]
    [InlineData(" setvalue ", "setValue")]
    [InlineData("somethingElse", "somethingElse")]
    public void Older_spellings_map_to_the_standard_name(string written, string canonical)
        => Assert.Equal(canonical, WorkflowVocabulary.Canonical(written));

    [Fact]
    public void Nothing_is_offered_that_nothing_runs()
    {
        Assert.False(WorkflowVocabulary.IsSupported("getValue"));
        Assert.False(WorkflowVocabulary.IsSupported("Lookup"));
        Assert.False(WorkflowVocabulary.IsSupported(""));
        Assert.All(WorkflowVocabulary.Actions, a => Assert.NotEqual(WorkflowRunsIn.None, a.RunsIn));
        Assert.Equal(WorkflowVocabulary.Actions.Count, WorkflowVocabulary.Actions.Select(a => a.Name.ToLowerInvariant()).Distinct().Count());
    }

    [Fact]
    public void Each_event_offers_only_its_own_actions()
    {
        var onLoad = WorkflowVocabulary.ForEvent("OnLoad").Select(a => a.Name).ToList();
        var onSave = WorkflowVocabulary.ForEvent("onsave").Select(a => a.Name).ToList();
        Assert.Contains("callApi", onLoad);
        Assert.DoesNotContain("save", onLoad);
        Assert.Contains("save", onSave);
        Assert.Contains("evaluateRouting", onSave);
        Assert.DoesNotContain("callApi", onSave);
        Assert.Equal(WorkflowVocabulary.Actions.Count, WorkflowVocabulary.ForEvent("OnTimer").Count());
    }

    [Fact]
    public void The_engine_reads_v5_steps_and_studio_steps_alike()
    {
        const string json = """
            {"events":{"OnSave":[
              {"action":"setValue","target":"Session.Phone","value":"{{Fields.Phone}}"},
              {"actionType":"setValue","parameters":{"target":"Session.City","value":"Pune"}}
            ]},"routeRules":[{"when":"true","route":"tasks","replace":true}]}
            """;
        var def = JsonSerializer.Deserialize<WorkflowDefinition>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        var steps = def.Events["OnSave"];
        Assert.All(steps, s => Assert.Equal("setValue", s.ActionType));
        Assert.Equal("Session.Phone", steps[0].Parameters!["target"]!.ToString());
        Assert.Equal("Session.City", steps[1].Parameters!["target"]!.ToString());
        Assert.Equal(("tasks", true), (def.RouteRules![0].Route, def.RouteRules[0].Replace));

        // Written back, it is one shape: actionType + parameters, no stray "action".
        var back = JsonSerializer.Serialize(def);
        Assert.DoesNotContain("\"action\"", back);
        Assert.Contains("\"ActionType\":\"setValue\"", back);
    }

    private sealed class Counting(string type) : IActionHandler
    {
        public int Runs;
        public string Type => type;
        public Task HandleAsync<TSelected, TParent, TChild>(WorkflowAction action, WorkflowContext<TSelected, TParent, TChild> ctx)
        {
            Runs++;
            return Task.CompletedTask;
        }
    }

    private sealed class Always : IExpressionEvaluator
    {
        public bool EvaluateBoolean(string expression, IDictionary<string, object?>? items = null) => true;
    }

    [Fact]
    public async Task The_engine_finds_a_handler_by_any_spelling_of_its_action()
    {
        var save = new Counting("save");
        var config = new Counting("saveworkflowconfig");
        var engine = new HiggsWorkflowEngine(new IActionHandler[] { save, config }, new Always());
        var ctx = new WorkflowContext<object, object, object>
        {
            TriggerEvent = new WorkflowEvent { EventType = "OnSave" },
            Workflow = new WorkflowDefinition
            {
                Events = { ["OnSave"] = new() { new() { ActionType = "Save" }, new() { ActionType = "workflowjson" }, new() { ActionType = "getValue" } } },
            },
        };

        await engine.RunAsync(ctx);

        Assert.Equal((1, 1), (save.Runs, config.Runs));
    }

    [Fact]
    public void A_studio_step_flattens_to_a_v5_step()
    {
        using var doc = JsonDocument.Parse("""{"actionType":"Save","condition":"x","parameters":{"url":"/a","method":"POST"}}""");
        var flat = RuntimeWorkflowSteps.Flatten(doc.RootElement);
        Assert.Equal("save", flat.GetProperty("action").GetString());
        Assert.Equal("/a", flat.GetProperty("url").GetString());
        Assert.Equal("x", flat.GetProperty("condition").GetString());
        Assert.False(flat.TryGetProperty("parameters", out _));

        using var v5 = JsonDocument.Parse("""{"action":"callApi","url":"/b","parameters":{"url":"/ignored","bindAs":"items"}}""");
        var kept = RuntimeWorkflowSteps.Flatten(v5.RootElement);
        Assert.Equal("/b", kept.GetProperty("url").GetString());       // beside the name wins
        Assert.Equal("items", kept.GetProperty("bindAs").GetString());
    }
}
