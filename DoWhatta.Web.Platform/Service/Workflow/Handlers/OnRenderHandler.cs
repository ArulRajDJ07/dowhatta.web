using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Workflow.Handlers
{
    /// <summary>
    /// Handler for "onrender" action type.
    /// Fetches PageField metadata from API and maps them to HiggsField collection.
    /// Populates the Parent section's Fields collection with metadata for rendering in the UI.
    /// </summary>
    public class OnRenderHandler : IActionHandler
    {
        public string Type => "onrender";

        private readonly IEntitlementService _entitlement;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public OnRenderHandler(IEntitlementService entitlement)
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
                    "OnRenderHandler: Action parameters are required.");

            var pageSectionId = ExtractPageSectionId(action, ctx);

            if (!pageSectionId.HasValue)
                throw new InvalidOperationException(
                    "OnRenderHandler: Could not extract PageSectionId from action or context.");

            var apiSection = await _entitlement.GetSectionDetails(pageSectionId.Value);

            if (apiSection == null)
                return;

            if (TryGetEntityDataBindingConfig(action, out var bindingConfig))
            {
                try
                {
                    var resolvedUrl = ResolveUrlTemplate(bindingConfig);
                    var entityRows = await _entitlement.GetWorkflowAsync(resolvedUrl);

                    if (entityRows != null && entityRows.Count > 0)
                    {
                        var entity = entityRows[0];
                        ApplyEntityBinding(apiSection, entity);
                    }
                }
                catch
                {
                }
            }

            var use = GetParameter(action, "use") ?? "EntityMeta";
            ctx.Items[use] = apiSection;
            ctx.Items["RenderedSections"] = apiSection;
        }

        #region Entity Data Binding

        private bool TryGetEntityDataBindingConfig(
            WorkflowAction action,
            out Dictionary<string, object> bindingConfig)
        {
            bindingConfig = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            if (!action.Parameters.TryGetValue("EnitityDataBinding", out var bindingObj))
                return false;

            if (bindingObj is Dictionary<string, object> directDict)
            {
                bindingConfig = new Dictionary<string, object>(directDict, StringComparer.OrdinalIgnoreCase);
                return true;
            }

            if (bindingObj is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Object)
            {
                var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(
                    jsonElement.GetRawText(),
                    _jsonOptions);

                if (dict != null)
                {
                    bindingConfig = new Dictionary<string, object>(dict, StringComparer.OrdinalIgnoreCase);
                    return true;
                }
            }

            return false;
        }

        private string ResolveUrlTemplate(Dictionary<string, object> bindingConfig)
        {
            if (!bindingConfig.TryGetValue("Url", out var urlObj) || urlObj == null)
                return string.Empty;

            var urlTemplate = urlObj.ToString();
            if (string.IsNullOrWhiteSpace(urlTemplate))
                return string.Empty;

            if (!bindingConfig.TryGetValue("parameters", out var parametersObj) || parametersObj == null)
                return urlTemplate;

            Dictionary<string, string>? parameters = null;

            if (parametersObj is Dictionary<string, string> directDict)
            {
                parameters = directDict;
            }
            else if (parametersObj is Dictionary<string, object> objDict)
            {
                parameters = objDict.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value?.ToString() ?? string.Empty);
            }
            else if (parametersObj is JsonElement paramsElement && paramsElement.ValueKind == JsonValueKind.Object)
            {
                parameters = JsonSerializer.Deserialize<Dictionary<string, string>>(
                    paramsElement.GetRawText(),
                    _jsonOptions);
            }

            if (parameters == null || parameters.Count == 0)
                return urlTemplate;

            var resolvedUrl = urlTemplate;

            foreach (var param in parameters)
            {
                var placeholder = $"{{{param.Key}}}";
                if (resolvedUrl.Contains(placeholder, StringComparison.OrdinalIgnoreCase))
                {
                    resolvedUrl = resolvedUrl.Replace(
                        placeholder,
                        param.Value,
                        StringComparison.OrdinalIgnoreCase);
                }
            }

            return resolvedUrl;
        }

        private void ApplyEntityBinding(
            PageSectionsResponceDTO apiSection,
            Dictionary<string, object> entity)
        {
            if (apiSection?.Fields == null || entity == null)
                return;

            var entityLookup = new Dictionary<string, object>(entity, StringComparer.OrdinalIgnoreCase);

            foreach (var field in apiSection.Fields)
            {
                var key = !string.IsNullOrWhiteSpace(field.EntityFieldName)
                    ? field.EntityFieldName
                    : field.FieldName;

                if (string.IsNullOrWhiteSpace(key))
                    continue;

                if (entityLookup.TryGetValue(key, out var value))
                {
                    field.Value = ToValueString(value);
                }
            }
        }

        private string ToValueString(object? value)
        {
            if (value == null)
                return string.Empty;

            if (value is string s)
                return s;

            if (value is bool b)
                return b ? "true" : "false";

            if (value is DateTime dt)
                return dt.ToString("O");

            if (value is int or long or double or decimal or float)
                return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;

            if (value is JsonElement jsonElement)
            {
                return jsonElement.ValueKind switch
                {
                    JsonValueKind.String => jsonElement.GetString() ?? string.Empty,
                    JsonValueKind.Number => jsonElement.GetRawText(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    JsonValueKind.Null => string.Empty,
                    _ => jsonElement.GetRawText()
                };
            }

            return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        }

        #endregion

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
                    else if (jsonElement.ValueKind == JsonValueKind.String && int.TryParse(jsonElement.GetString(), out var jsonParsed))
                        pageSectionId = jsonParsed;
                }
            }

            if (!pageSectionId.HasValue && action.Parameters.TryGetValue("parameters", out var nestedParams))
            {
                Dictionary<string, object>? paramDict = null;

                if (nestedParams is Dictionary<string, object> directDict)
                {
                    paramDict = directDict;
                }
                else if (nestedParams is JsonElement paramsElement && paramsElement.ValueKind == JsonValueKind.Object)
                {
                    paramDict = JsonSerializer.Deserialize<Dictionary<string, object>>(paramsElement.GetRawText(), _jsonOptions);
                }

                if (paramDict?.TryGetValue("PageSectionId", out var nestedSectionId) == true)
                {
                    if (nestedSectionId is int intId)
                        pageSectionId = intId;
                    else if (nestedSectionId is string strId && int.TryParse(strId, out var parsedId))
                        pageSectionId = parsedId;
                    else if (nestedSectionId is JsonElement jsonElement)
                    {
                        if (jsonElement.ValueKind == JsonValueKind.Number && jsonElement.TryGetInt32(out var jsonInt))
                            pageSectionId = jsonInt;
                        else if (jsonElement.ValueKind == JsonValueKind.String && int.TryParse(jsonElement.GetString(), out var jsonParsed))
                            pageSectionId = jsonParsed;
                    }
                }
            }

            if (!pageSectionId.HasValue && ctx.Parent is PageSectionsResponceDTO section)
            {
                pageSectionId = section.PageSectionId;
            }

            return pageSectionId;
        }

        #endregion
    }
}
