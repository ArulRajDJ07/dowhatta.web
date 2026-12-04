using System.Collections.Generic;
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

public class WorkflowAction
{
    [JsonIgnore]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    [JsonPropertyName("actionType")]
    public string ActionType { get; set; } = string.Empty;
    
    [JsonPropertyName("parameters")]
    public Dictionary<string, object> Parameters { get; set; } = new();
}

public class RouteRule
{
    [JsonIgnore]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    [JsonPropertyName("when")]
    public string When { get; set; } = string.Empty;
    
    [JsonPropertyName("goToStage")]
    public string GoToStage { get; set; } = string.Empty;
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
