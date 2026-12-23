using System.Text.Json;
using System.Text.Json.Nodes;
using DoWhatta.WorkflowEngine;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Reads a workflow step however it was written, so a workflow made in Studio runs the same as a v5 seed.
    /// Studio writes <c>{"actionType":"Save","parameters":{"url":"..."}}</c>; the seeds write <c>{"action":"save","url":"..."}</c>.
    /// Both become <c>{"action":"save","url":"..."}</c>, with the action's standard name (<see cref="WorkflowVocabulary"/>).
    /// </summary>
    public static class RuntimeWorkflowSteps
    {
        public static JsonElement Flatten(JsonElement step)
        {
            if (step.ValueKind != JsonValueKind.Object) return step;
            var flat = new JsonObject();
            string? name = null;
            foreach (var p in step.EnumerateObject())
            {
                if (p.Name.Equals("action", StringComparison.OrdinalIgnoreCase) || p.Name.Equals("actionType", StringComparison.OrdinalIgnoreCase))
                {
                    if (p.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.Value.GetString())) name ??= p.Value.GetString();
                    continue;
                }
                if (p.Name.Equals("parameters", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.Object) continue;
                flat[p.Name] = JsonNode.Parse(p.Value.GetRawText());
            }
            // Settings in "parameters" fill in what isn't written beside the action name.
            foreach (var p in step.EnumerateObject())
                if (p.Name.Equals("parameters", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.Object)
                    foreach (var q in p.Value.EnumerateObject())
                        if (!flat.Any(kv => kv.Key.Equals(q.Name, StringComparison.OrdinalIgnoreCase)))
                            flat[q.Name] = JsonNode.Parse(q.Value.GetRawText());
            flat["action"] = WorkflowVocabulary.Canonical(name);
            using var doc = JsonDocument.Parse(flat.ToJsonString());
            return doc.RootElement.Clone();
        }
    }
}
