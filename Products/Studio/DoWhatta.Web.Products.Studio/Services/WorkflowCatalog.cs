using DoWhatta.Web.Products.Studio.Models;
using DoWhatta.WorkflowEngine;

namespace DoWhatta.Web.Products.Studio.Services
{
    /// <summary>
    /// What the workflow builders offer: the events and actions of the shared workflow vocabulary
    /// (DoWhatta.WorkflowEngine.WorkflowVocabulary), so Studio never adds a step that nothing carries out.
    /// An action already in a workflow that isn't in the vocabulary still shows, marked as not run.
    /// </summary>
    public static class WorkflowCatalog
    {
        public static List<ActionTemplate> Actions() => WorkflowVocabulary.Actions.Select(ToTemplate).ToList();

        public static List<TriggerTemplate> Events() => WorkflowVocabulary.Events
            .Select(e => new TriggerTemplate { Name = e.Label, Type = e.Name, Description = e.Description, Icon = e.Icon })
            .ToList();

        /// <summary>The template for an action in a workflow, whatever its spelling; an "isn't run" one when unknown.</summary>
        public static ActionTemplate Find(string? actionType)
            => WorkflowVocabulary.Find(actionType) is { } info
                ? ToTemplate(info)
                : new ActionTemplate
                {
                    ActionType = actionType ?? string.Empty,
                    Label = string.IsNullOrWhiteSpace(actionType) ? "Unknown action" : actionType,
                    Icon = "fe-alert-triangle",
                    Description = "Nothing runs this action: replace it with one from the list.",
                    Category = "Not run",
                };

        private static ActionTemplate ToTemplate(WorkflowActionInfo info) => new()
        {
            ActionType = info.Name,
            Label = info.Label,
            Description = info.Description,
            Icon = info.Icon,
            Category = info.Category,
            RequiredParameters = info.Parameters.ToList(),
        };
    }
}
