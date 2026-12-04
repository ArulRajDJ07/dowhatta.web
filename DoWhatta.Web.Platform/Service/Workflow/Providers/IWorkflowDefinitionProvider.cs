
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.WorkflowEngine;

namespace DoWhatta.Web.Platform.Service.Workflow.Providers
{
    /// <summary>
    /// Application-level service that knows how to get/parse workflow definition
    /// for a given PageSectionsResponceDTO. This is where you read WorkflowJson / SaveConfigJson.
    /// </summary>
    public interface IWorkflowDefinitionProvider
    {
        Task<WorkflowDefinition> GetWorkflowDefinitionAsync(PageSectionsResponceDTO section);
        
        Task<WorkflowDefinition> GetWorkflowDefinitionFromJsonAsync(string workflowJson);
    }
}
