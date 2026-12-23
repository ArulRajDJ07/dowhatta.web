using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DoWhatta.WorkflowEngine
{
    /// <summary>
    /// Unit of work inside a workflow event. Reads both ways a step is written (see <see cref="WorkflowVocabulary"/>):
    /// Studio's <c>{"actionType":"callApi","parameters":{"url":"..."}}</c> and the v5 seeds'
    /// <c>{"action":"callApi","url":"..."}</c>, where the settings sit beside the action name.
    /// </summary>
    public class WorkflowAction : IJsonOnDeserialized
    {
        /// <summary>
        /// Logical action type. Example: "save", "validatePage", "callApi".
        /// </summary>
        public string ActionType { get; set; } = string.Empty;

        /// <summary>The v5 spelling of <see cref="ActionType"/>; only read, never written.</summary>
        [JsonPropertyName("action")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Action
        {
            get => null;
            set { if (!string.IsNullOrWhiteSpace(value)) ActionType = value; }
        }

        /// <summary>
        /// Optional boolean condition expression.
        /// </summary>
        public string? Condition { get; set; }

        /// <summary>
        /// Free-form parameter bag that handlers can interpret.
        /// </summary>
        public Dictionary<string, object?>? Parameters { get; set; }

        /// <summary>Settings written beside the action name (v5 style); moved into <see cref="Parameters"/> once read.</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? Extra { get; set; }

        void IJsonOnDeserialized.OnDeserialized()
        {
            if (Extra == null || Extra.Count == 0) return;
            Parameters ??= new Dictionary<string, object?>();
            foreach (var (key, value) in Extra)
                if (!Parameters.ContainsKey(key)) Parameters[key] = value;
            Extra = null;
        }
    }
}
