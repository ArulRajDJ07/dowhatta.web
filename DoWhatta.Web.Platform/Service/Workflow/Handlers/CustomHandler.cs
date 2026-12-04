using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Workflow.Handlers
{
    /// <summary>
    /// Handler for custom workflow actions.
    /// Executes custom business logic based on the event type.
    /// </summary>
    public class CustomHandler : IActionHandler
    {
        public string Type => "Custom";

        private readonly IEntitlementService _entitlement;

        public CustomHandler(IEntitlementService entitlement)
        {
            _entitlement = entitlement;
        }

        public async Task HandleAsync<TSelected, TParent, TChild>(
            WorkflowAction action,
            WorkflowContext<TSelected, TParent, TChild> ctx)
        {
            if (ctx == null)
                throw new ArgumentNullException(nameof(ctx));

            if (action?.Parameters == null)
                throw new InvalidOperationException(
                    "CustomHandler: Action parameters are required.");

            var eventType = GetParameter(action, "eventType");

            if (string.IsNullOrWhiteSpace(eventType))
                throw new InvalidOperationException(
                    "CustomHandler: 'eventType' parameter is required.");

            // Store the custom event type in context for use by other handlers
            ctx.Items["CustomEventType"] = eventType;

            // Custom handlers can be extended to perform specific actions based on event type
            // For now, this is a placeholder for future custom logic
            await Task.CompletedTask;
        }

        private string GetParameter(WorkflowAction action, string key)
        {
            if (action.Parameters.TryGetValue(key, out var value))
            {
                return value?.ToString() ?? string.Empty;
            }
            return string.Empty;
        }
    }
}
