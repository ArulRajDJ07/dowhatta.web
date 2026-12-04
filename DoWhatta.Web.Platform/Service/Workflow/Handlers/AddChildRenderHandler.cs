using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Workflow.Handlers
{
    /// <summary>
    /// Handler for "AddChildRender" action type.
    /// Similar to OnRenderHandler but skips entity data binding.
    /// Used for creating new nodes where no existing entity data is available.
    /// Fetches only PageField metadata from API without binding existing entity values.
    /// </summary>
    public class AddChildRenderHandler : IActionHandler
    {
        public string Type => "AddChildRender";

        private readonly IEntitlementService _entitlement;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public AddChildRenderHandler(IEntitlementService entitlement)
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
                    "AddChildRenderHandler: Action parameters are required.");

            var pageSectionId = ExtractPageSectionId(action, ctx);

            if (!pageSectionId.HasValue)
                throw new InvalidOperationException(
                    "AddChildRenderHandler: Could not extract PageSectionId from action or context.");

            // Fetch section metadata from API (only metadata, no entity binding)
            var apiSection = await _entitlement.GetSectionDetails(pageSectionId.Value);

            if (apiSection == null)
                return;

            // NOTE: Unlike OnRenderHandler, we do NOT call TryGetEntityDataBindingConfig
            // This is the key difference - we skip entity data binding for new node creation

            // Store the metadata in context for UI consumption
            var use = GetParameter(action, "use") ?? "EntityMeta";
            ctx.Items[use] = apiSection;
            ctx.Items["RenderedSections"] = apiSection;
        }

        #region Helpers

        private string GetParameter(WorkflowAction action, string key)
        {
            if (action.Parameters.TryGetValue(key, out var value))
            {
                return value?.ToString() ?? string.Empty;
            }
            return string.Empty;
        }

        private int? ExtractPageSectionId<TSelected, TParent, TChild>(
            WorkflowAction action,
            WorkflowContext<TSelected, TParent, TChild> ctx)
        {
            int? pageSectionId = null;

            // Try from action parameters first
            if (action.Parameters.TryGetValue("PageSectionId", out var sectionIdObj))
            {
                if (sectionIdObj is int intId)
                    pageSectionId = intId;
                else if (sectionIdObj is string strId && int.TryParse(strId, out var parsedId))
                    pageSectionId = parsedId;
                else if (sectionIdObj is JsonElement jsonElement)
                {
                    if (jsonElement.ValueKind == JsonValueKind.Number && jsonElement.TryGetInt32(out var jsonInt))
                        pageSectionId = jsonInt;
                    else if (jsonElement.ValueKind == JsonValueKind.String)
                    {
                        var jsonStr = jsonElement.GetString();
                        if (!string.IsNullOrWhiteSpace(jsonStr) && int.TryParse(jsonStr, out var jsonParsedId))
                            pageSectionId = jsonParsedId;
                    }
                }
            }

            // Fallback: Try from Parent (if Parent is PageSectionsResponceDTO)
            if (!pageSectionId.HasValue && ctx.Parent is PageSectionsResponceDTO section)
            {
                pageSectionId = section.PageSectionId;
            }

            return pageSectionId;
        }

        #endregion
    }
}
