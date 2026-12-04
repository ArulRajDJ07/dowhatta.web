
using System.Collections.Generic;

namespace DoWhatta.WorkflowEngine
{
    /// <summary>
    /// Generic workflow context used by the engine and handlers.
    /// </summary>
    public class WorkflowContext<TSelected, TParent, TChild>
    {
        public TSelected? Selected { get; set; }
        public TParent? Parent { get; set; }
        public IEnumerable<TChild>? Children { get; set; }

        /// <summary>
        /// Raw workflow JSON (optional, if you keep it for debugging).
        /// </summary>
        public string? WorkflowJson { get; set; }

        /// <summary>
        /// Raw save configuration JSON (optional).
        /// </summary>
        public string? SaveConfigJson { get; set; }

        /// <summary>
        /// Arbitrary runtime items: user, tokens, correlation ids etc.
        /// </summary>
        public Dictionary<string, object?> Items { get; set; } = new();

        /// <summary>
        /// Event that triggered this workflow (OnSave, OnLoad, OnFieldChange etc.).
        /// </summary>
        public WorkflowEvent? TriggerEvent { get; set; }

        /// <summary>
        /// Parsed workflow definition.
        /// </summary>
        public WorkflowDefinition? Workflow { get; set; }
    }
}
