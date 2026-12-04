
using System.Collections.Generic;

namespace DoWhatta.WorkflowEngine
{
    /// <summary>
    /// Abstraction for condition evaluation. You can plug in a real engine later.
    /// </summary>
    public interface IExpressionEvaluator
    {
        bool EvaluateBoolean(string expression, IDictionary<string, object?>? items = null);
    }
}
