
using System;
using System.Collections.Generic;

namespace DoWhatta.WorkflowEngine
{
    /// <summary>
    /// Minimal implementation that understands a few simple cases.
    /// Replace with a proper expression engine in your real solution.
    /// </summary>
    public class BasicExpressionEvaluator : IExpressionEvaluator
    {
        public bool EvaluateBoolean(string expression, IDictionary<string, object?>? items = null)
        {
            if (string.IsNullOrWhiteSpace(expression))
                return true;

            var trimmed = expression.Trim().ToLowerInvariant();

            if (trimmed is "true" or "1")
                return true;

            if (trimmed is "false" or "0")
                return false;

            // Fallback: for now, anything non-empty is treated as true.
            // Plug in a proper expression parser as needed.
            return true;
        }
    }
}
