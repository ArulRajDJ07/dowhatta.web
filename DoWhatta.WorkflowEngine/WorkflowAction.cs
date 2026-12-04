
using System.Collections.Generic;

namespace DoWhatta.WorkflowEngine
{
    /// <summary>
    /// Unit of work inside a workflow event.
    /// </summary>
    public class WorkflowAction
    {
        /// <summary>
        /// Logical action type. Example: "Save", "Validate", "CallApi".
        /// </summary>
        public string ActionType { get; set; } = string.Empty;

        /// <summary>
        /// Optional boolean condition expression.
        /// </summary>
        public string? Condition { get; set; }

        /// <summary>
        /// Free-form parameter bag that handlers can interpret.
        /// </summary>
        public Dictionary<string, object?>? Parameters { get; set; }
    }
}
