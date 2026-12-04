using DoWhatta.Web.Products.Studio.Models;
using System.Text.Json;

namespace DoWhatta.Web.Products.Studio.Services
{
    public static class WorkflowJsonHelper
    {
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };

        public static WorkflowDefinition DeserializeWorkflow(string? workflowJson)
        {
            if (string.IsNullOrWhiteSpace(workflowJson))
            {
                return CreateEmptyWorkflowDefinition();
            }

            try
            {
                var workflow = JsonSerializer.Deserialize<WorkflowDefinition>(workflowJson, _jsonOptions)
                    ?? CreateEmptyWorkflowDefinition();
                
                // Migrate old workflowjson actions to saveworkflowconfig
                MigrateOldWorkflowActions(workflow);
                
                return workflow;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deserializing workflow JSON: {ex.Message}");
                return CreateEmptyWorkflowDefinition();
            }
        }

        public static string SerializeWorkflow(WorkflowDefinition workflowDefinition)
        {
            try
            {
                return JsonSerializer.Serialize(workflowDefinition, _jsonOptions);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error serializing workflow: {ex.Message}");
                return "{}";
            }
        }

        public static List<WorkflowTrigger> ConvertEventsToTriggers(
            WorkflowDefinition workflowDefinition, 
            List<TriggerTemplate> triggerTemplates)
        {
            var triggers = new List<WorkflowTrigger>();

            foreach (var eventEntry in workflowDefinition.Events)
            {
                var template = triggerTemplates.FirstOrDefault(t => t.Type == eventEntry.Key);
                var trigger = new WorkflowTrigger
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = template?.Name ?? eventEntry.Key,
                    Type = eventEntry.Key,
                    Description = template?.Description ?? "",
                    Icon = template?.Icon ?? "fe-zap",
                    Actions = eventEntry.Value,
                    IsExpanded = false // Keep triggers collapsed when loading workflow
                };
                triggers.Add(trigger);
            }

            return triggers;
        }

        public static void UpdateWorkflowFromTriggers(
            WorkflowDefinition workflowDefinition,
            List<WorkflowTrigger> triggers)
        {
            workflowDefinition.Events.Clear();
            foreach (var trigger in triggers)
            {
                workflowDefinition.Events[trigger.Type] = trigger.Actions;
            }
        }

        private static WorkflowDefinition CreateEmptyWorkflowDefinition()
        {
            return new WorkflowDefinition
            {
                Stage = "Draft",
                Events = new Dictionary<string, List<WorkflowAction>>(),
                RouteRules = new List<RouteRule>(),
                AssignmentRules = new List<AssignmentRule>()
            };
        }

        private static void MigrateOldWorkflowActions(WorkflowDefinition workflow)
        {
            foreach (var eventEntry in workflow.Events)
            {
                foreach (var action in eventEntry.Value)
                {
                    // Rename workflowjson to saveworkflowconfig
                    if (action.ActionType == "workflowjson")
                    {
                        action.ActionType = "saveworkflowconfig";
                        Console.WriteLine("Migrated workflowjson action to saveworkflowconfig");
                    }
                }
            }
        }
    }
}
