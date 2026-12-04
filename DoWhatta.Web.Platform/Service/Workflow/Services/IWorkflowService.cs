using System.Threading.Tasks;
using DoWhatta.WorkflowEngine;

namespace DoWhatta.Web.Platform.Service.Workflow.Services
{
    /// <summary>
    /// Generic workflow service for triggering workflow actions
    /// for any entity type (Product, Feature, Page, Section).
    /// </summary>
    public interface IWorkflowService
    {
        /// <summary>
        /// Runs a workflow with the specified event and context.
        /// </summary>
        Task RunWorkflowAsync<TSelected, TParent, TChild>(
            WorkflowContext<TSelected, TParent, TChild> context);
    }
}
