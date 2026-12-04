using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.WorkflowEngine;

namespace DoWhatta.Web.Platform.Service.Workflow.Providers
{
    public class JsonWorkflowDefinitionProvider : IWorkflowDefinitionProvider
    {
        private static readonly JsonSerializerOptions _options = new()
        {
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        public Task<WorkflowDefinition> GetWorkflowDefinitionAsync(PageSectionsResponceDTO section)
        {
            if (string.IsNullOrWhiteSpace(section.WorkflowJson))
            {
                return Task.FromResult(new WorkflowDefinition());
            }

            return Task.FromResult(DeserializeWorkflowDefinition(section.WorkflowJson));
        }

        public Task<WorkflowDefinition> GetWorkflowDefinitionFromJsonAsync(string workflowJson)
        {
            if (string.IsNullOrWhiteSpace(workflowJson))
            {
                return Task.FromResult(new WorkflowDefinition());
            }

            return Task.FromResult(DeserializeWorkflowDefinition(workflowJson));
        }

        private WorkflowDefinition DeserializeWorkflowDefinition(string workflowJson)
        {
            try
            {
                var def = JsonSerializer.Deserialize<WorkflowDefinition>(workflowJson, _options);
                return def ?? new WorkflowDefinition();
            }
            catch(Exception ex)
            {
                // Return empty definition if deserialization fails
                return new WorkflowDefinition
                {
                    Events = new Dictionary<string, List<WorkflowAction>>()
                };
            }
        }
    }
}
