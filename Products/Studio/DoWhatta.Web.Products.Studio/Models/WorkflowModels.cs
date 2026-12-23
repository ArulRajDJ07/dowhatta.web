using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DoWhatta.Web.Products.Studio.Models;

public class WorkflowDefinition
{
    [JsonPropertyName("stage")]
    public string Stage { get; set; } = "Draft";
    
    [JsonPropertyName("events")]
    public Dictionary<string, List<WorkflowAction>> Events { get; set; } = new();
    
    [JsonPropertyName("routeRules")]
    public List<RouteRule> RouteRules { get; set; } = new();
    
    [JsonPropertyName("assignmentRules")]
    public List<AssignmentRule> AssignmentRules { get; set; } = new();
}

public class WorkflowAction : IJsonOnDeserialized
{
    [JsonIgnore]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    [JsonPropertyName("actionType")]
    public string ActionType { get; set; } = string.Empty;
    
    [JsonPropertyName("parameters")]
    public Dictionary<string, object> Parameters { get; set; } = new();

    /// <summary>The v5 seeds write {"action":"save","url":...}; read as ActionType, never written.</summary>
    [JsonPropertyName("action")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Action
    {
        get => null;
        set { if (!string.IsNullOrWhiteSpace(value)) ActionType = value; }
    }

    /// <summary>Settings written beside the action name (v5 style); moved into Parameters once read.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        if (Extra == null || Extra.Count == 0) return;
        foreach (var (key, value) in Extra)
            if (!Parameters.ContainsKey(key)) Parameters[key] = value;
        Extra = null;
    }
}

public class RouteRule
{
    [JsonIgnore]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    [JsonPropertyName("when")]
    public string When { get; set; } = string.Empty;
    
    [JsonPropertyName("goToStage")]
    public string GoToStage { get; set; } = string.Empty;

    /// <summary>The app page to open when the rule holds (evaluateRouting on published pages), e.g. "onboarding/profile".</summary>
    [JsonPropertyName("route")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Route { get; set; }

    /// <summary>Replace the current page in the history, so Back doesn't return to it.</summary>
    [JsonPropertyName("replace")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Replace { get; set; }
}

public class AssignmentRule
{
    [JsonIgnore]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    [JsonPropertyName("when")]
    public string When { get; set; } = string.Empty;
    
    [JsonPropertyName("assignTo")]
    public string AssignTo { get; set; } = string.Empty;
}

public class WorkflowTrigger
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public List<WorkflowAction> Actions { get; set; } = new();
    public bool IsExpanded { get; set; } = false;
}

public class ActionTemplate
{
    public string ActionType { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public List<string> RequiredParameters { get; set; } = new();
}
