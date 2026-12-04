using Higgs.Blazor.Common;
using Higgs.Blazor.Foundation.Data;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor.Builder;

namespace DoWhatta.Web.Platform.Service.Workflow.Handlers
{
    public class LookupHandler : IActionHandler
    {
        public string Type => "Lookup";

        private readonly IHiggsDataDispatcher _dispatcher;

        public LookupHandler(IHiggsDataDispatcher dispatcher)
        {
            _dispatcher = dispatcher;
        }

        public async Task HandleAsync<TSelected, TParent, TChild>(
            WorkflowAction action,
            WorkflowContext<TSelected, TParent, TChild> ctx)
        {
            if (!ctx.Items.TryGetValue("Event.Field", out var f) ||
                f is not HiggsField field)
                return;

            string? search = ctx.Items.TryGetValue("Event.SearchText", out var s)
                ? s?.ToString()
                : null;

            var result = await _dispatcher.LoadDataAsync(field, search);

            ctx.Items["Lookup.Result"] = result;
        }
    }
}
