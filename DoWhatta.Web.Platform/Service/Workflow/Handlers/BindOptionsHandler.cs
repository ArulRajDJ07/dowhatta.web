using DoWhatta.WorkflowEngine;

namespace DoWhatta.Web.Platform.Service.Workflow.Handlers
{
    public class BindOptionsHandler : IActionHandler
    {
        public string Type => "BindOptions";

        public Task HandleAsync<TSelected, TParent, TChild>(
            WorkflowAction action,
            WorkflowContext<TSelected, TParent, TChild> ctx)
        {
            var fieldKey = action.Parameters["FieldKey"]?.ToString();
            var source = action.Parameters["Source"]?.ToString();

            if (string.IsNullOrWhiteSpace(fieldKey) ||
                string.IsNullOrWhiteSpace(source))
                return Task.CompletedTask;

            if (ctx.Items.TryGetValue(source, out var data))
            {
                ctx.Items[$"Field.Options.{fieldKey}"] = data;
            }

            return Task.CompletedTask;
        }
    }
}
