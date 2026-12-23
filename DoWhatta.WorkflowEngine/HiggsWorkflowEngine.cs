
using System;
using System.Linq;
using System.Threading.Tasks;

namespace DoWhatta.WorkflowEngine
{
    /// <summary>
    /// Core engine that resolves events and dispatches actions to handlers.
    /// This project does NOT know anything about DoWhatta, HTTP, or persistence.
    /// </summary>
    public class HiggsWorkflowEngine : IHiggsWorkflowEngine
    {
        private readonly IActionHandler[] _handlers;
        private readonly IExpressionEvaluator _expr;

        public HiggsWorkflowEngine(
            System.Collections.Generic.IEnumerable<IActionHandler> handlers,
            IExpressionEvaluator expr)
        {
            _handlers = handlers.ToArray();
            _expr = expr;
        }

        public async Task RunAsync<TSelected, TParent, TChild>(
            WorkflowContext<TSelected, TParent, TChild> ctx)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));

            var eventKey = ctx.TriggerEvent?.EventType;
            if (string.IsNullOrWhiteSpace(eventKey))
                return;

            if (ctx.Workflow == null ||
                !ctx.Workflow.Events.TryGetValue(eventKey, out var actions) ||
                actions == null ||
                actions.Count == 0)
            {
                return;
            }

            foreach (var action in actions)
            {
                if (!string.IsNullOrWhiteSpace(action.Condition))
                {
                    if (!_expr.EvaluateBoolean(action.Condition, ctx.Items))
                        continue;
                }

                var handler = _handlers.FirstOrDefault(h =>
                    WorkflowVocabulary.Canonical(h.Type).Equals(WorkflowVocabulary.Canonical(action.ActionType), StringComparison.OrdinalIgnoreCase));

                if (handler == null)
                    continue;

                await handler.HandleAsync(action, ctx);
            }
        }
    }
}
