

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DoWhatta.WorkflowEngine
{
    /// <summary>
    /// Root workflow configuration.
    /// Events => list of actions to execute.
    /// </summary>
    public class WorkflowDefinition
    {
        [JsonPropertyName("stage")]
        public string? Stage { get; set; }

        [JsonPropertyName("events")]
        public Dictionary<string, List<WorkflowAction>> Events { get; set; } = new();

        [JsonPropertyName("routeRules")]
        public List<RouteRule>? RouteRules { get; set; }

        [JsonPropertyName("assignmentRules")]
        public List<AssignmentRule>? AssignmentRules { get; set; }
    }

    public class RouteRule
    {
        [JsonPropertyName("when")]
        public string? When { get; set; }

        [JsonPropertyName("goToStage")]
        public string? GoToStage { get; set; }
    }

    public class AssignmentRule
    {
        [JsonPropertyName("when")]
        public string? When { get; set; }

        [JsonPropertyName("assignTo")]
        public string? AssignTo { get; set; }
    }
}

