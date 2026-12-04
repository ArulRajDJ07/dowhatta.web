using System;
using System.Threading.Tasks;
using DoWhatta.WorkflowEngine;

namespace DoWhatta.Web.Platform.Service.Workflow.Services
{
    /// <summary>
    /// Generic workflow service implementation that runs workflows
    /// for any entity type through the workflow engine.
    /// </summary>
    public class WorkflowService : IWorkflowService
    {
        private readonly IHiggsWorkflowEngine _engine;

        public WorkflowService(IHiggsWorkflowEngine engine)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }

        /// <summary>
        /// Runs a workflow with the provided context.
        /// </summary>
        public async Task RunWorkflowAsync<TSelected, TParent, TChild>(
            WorkflowContext<TSelected, TParent, TChild> context)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            if (context.TriggerEvent == null)
                throw new InvalidOperationException("WorkflowService: TriggerEvent is required.");

            if (context.Workflow == null)
                throw new InvalidOperationException("WorkflowService: Workflow definition is required.");

            await _engine.RunAsync(context);
        }
    }
}
