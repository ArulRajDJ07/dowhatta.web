using DoWhatta.Platform.DTO.Common;
using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.Service.Workflow.Handlers
{
    public class SaveWorkflowConfigHandler : IActionHandler
    {
        public string Type => "saveworkflowconfig";

        private readonly IEntitlementService _entitlement;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public SaveWorkflowConfigHandler(IEntitlementService entitlement)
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
                    "SaveWorkflowConfigHandler: Action parameters are required.");

            var url = GetParameter(action, "url");
            var use = GetParameter(action, "use");

            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException(
                    "SaveWorkflowConfigHandler: 'url' parameter is required.");

            // Resolve URL parameters
            var resolvedUrl = ResolveUrlParameters(action, url, ctx);

            // Build payload
            var payload = BuildPayload(action, ctx);
            var payloadJson = JsonSerializer.Serialize(payload);

            var response = await _entitlement
                .PostWorkflowAsync<object>(resolvedUrl, payloadJson);

            Console.WriteLine($"SaveWorkflowConfigHandler: Response - IsSuccessful: {response.IsSuccessful}, ResponseCode: {response.ResponseCode}");

            // Consider response successful if IsSuccessful=true OR ResponseCode is 2xx
            bool isSuccess = response.IsSuccessful || (response.ResponseCode >= 200 && response.ResponseCode < 300);
            
            if (!isSuccess)
            {
                var errorMsg = response.ToError() ?? $"HTTP {response.ResponseCode}";
                Console.WriteLine($"SaveWorkflowConfigHandler: API call failed - {errorMsg}");
                throw new InvalidOperationException(
                    $"SaveWorkflowConfigHandler: API call failed - {errorMsg}");
            }

            Console.WriteLine("SaveWorkflowConfigHandler: Workflow saved successfully");

            if (!string.IsNullOrWhiteSpace(use))
            {
                ctx.Items[use] = response;
                Console.WriteLine($"SaveWorkflowConfigHandler: Result stored with key '{use}'");
            }

            // Store success status in context for the caller
            ctx.Items["SaveWorkflowConfigSuccess"] = true;
            ctx.Items["SaveWorkflowConfigResponse"] = response;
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

        private string ResolveUrlParameters<TSelected, TParent, TChild>(
            WorkflowAction action,
            string url,
            WorkflowContext<TSelected, TParent, TChild> ctx)
        {
            var resolvedUrl = url;
            
            Console.WriteLine($"SaveWorkflowConfigHandler: Original URL template: {url}");

            if (action.Parameters.TryGetValue("parameters", out var parametersObj))
            {
                try
                {
                    // Check for parameterType (defaults to "expression" if not specified)
                    var parameterType = "expression";
                    if (action.Parameters.TryGetValue("parameterType", out var paramTypeObj))
                    {
                        parameterType = paramTypeObj?.ToString()?.ToLower() ?? "expression";
                    }

                    var parametersJson = JsonSerializer.Serialize(parametersObj);
                    var parameters = JsonSerializer.Deserialize<Dictionary<string, object>>(
                        parametersJson,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            object? fieldValue = null;

                            if (parameterType == "static")
                            {
                                // Static mode: use the value directly (no expression evaluation)
                                fieldValue = param.Value;
                            }
                            else
                            {
                                // Expression mode: try to resolve from context
                                
                                // Priority 1: Try to get from specific entity types in Parent
                                if (fieldValue == null && ctx.Parent != null)
                                {
                                    var paramValueStr = param.Value?.ToString() ?? "";
                                    
                                    // Match against known entity ID patterns
                                    if (paramValueStr.Equals("Id", StringComparison.OrdinalIgnoreCase) ||
                                        paramValueStr.Equals("{{Fields.Id}}", StringComparison.OrdinalIgnoreCase))
                                    {
                                        fieldValue = ctx.Parent switch
                                        {
                                            ProductFeatureResponse feature => feature.Id,
                                            ProductResponse product => product.Id,
                                            FeaturePageResponse page => page.Id,
                                            PageSectionsResponceDTO section => section.PageSectionId,
                                            PageSectionResponse sectionResp => sectionResp.Id,
                                            _ => null
                                        };
                                    }
                                    
                                    // Try reflection if not matched above
                                    if (fieldValue == null)
                                    {
                                        var parentType = ctx.Parent.GetType();
                                        var property = parentType.GetProperty(paramValueStr);
                                        if (property != null)
                                        {
                                            fieldValue = property.GetValue(ctx.Parent);
                                        }
                                    }
                                }

                                // Priority 2: Try from Children (HiggsFields)
                                if (fieldValue == null && ctx.Children is IEnumerable<HiggsField> fields)
                                {
                                    var paramValueStr = param.Value?.ToString() ?? "";
                                    
                                    fieldValue = fields
                                        .FirstOrDefault(f =>
                                            !string.IsNullOrWhiteSpace(f.EntityFieldName) &&
                                            f.EntityFieldName.Equals(
                                                paramValueStr.Replace("{{Fields.", "").Replace("}}", ""),
                                                StringComparison.OrdinalIgnoreCase))
                                        ?.Value;
                                }
                            }

                            if (fieldValue != null)
                            {
                                Console.WriteLine($"SaveWorkflowConfigHandler: Replacing {{{param.Key}}} with {fieldValue}");
                                
                                resolvedUrl = resolvedUrl.Replace(
                                    $"{{{param.Key}}}",
                                    fieldValue.ToString(),
                                    StringComparison.OrdinalIgnoreCase);
                                    
                                Console.WriteLine($"SaveWorkflowConfigHandler: Resolved URL after replacement: {resolvedUrl}");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"SaveWorkflowConfigHandler: URL resolve error - {ex.Message}");
                }
            }

            Console.WriteLine($"SaveWorkflowConfigHandler: Final resolved URL: {resolvedUrl}");
            return resolvedUrl;
        }

        private UpdateWorkflowJsonRequest BuildPayload<TSelected, TParent, TChild>(
            WorkflowAction action,
            WorkflowContext<TSelected, TParent, TChild> ctx)
        {
            var payload = new UpdateWorkflowJsonRequest();

            // ========================================
            // 1. Extract ID from specific entity types
            // ========================================
            int? entityId = null;

            if (ctx.Parent != null)
            {
                // Priority: Match specific entity types
                entityId = ctx.Parent switch
                {
                    ProductFeatureResponse feature => feature.Id,
                    ProductResponse product => product.Id,
                    FeaturePageResponse page => page.Id,
                    PageSectionsResponceDTO section => section.PageSectionId,
                    PageSectionResponse sectionResp => sectionResp.Id,
                    _ => null
                };
            }

            // Fallback: Try from Children (HiggsFields)
            if (!entityId.HasValue && ctx.Children is IEnumerable<HiggsField> fields)
            {
                var idField = fields.FirstOrDefault(f =>
                    !string.IsNullOrWhiteSpace(f.EntityFieldName) &&
                    f.EntityFieldName.Equals("Id", StringComparison.OrdinalIgnoreCase));

                if (idField?.Value != null &&
                    int.TryParse(idField.Value.ToString(), out var id))
                {
                    entityId = id;
                }
            }

            // Last resort: Try reflection for any parent type with Id property
            if (!entityId.HasValue && ctx.Parent != null)
            {
                var parentType = ctx.Parent.GetType();
                var idProperty = parentType.GetProperty("Id");
                if (idProperty != null)
                {
                    var idValue = idProperty.GetValue(ctx.Parent);
                    if (idValue != null && int.TryParse(idValue.ToString(), out var id))
                    {
                        entityId = id;
                    }
                }
            }

            if (entityId.HasValue)
            {
                payload.Id = entityId.Value;
            }

            // ========================================
            // 2. Extract WorkflowJson STRING (not parsed object)
            // ========================================
            string? workflowJsonString = null;

            if (ctx.Parent != null)
            {
                var parentType = ctx.Parent.GetType();
                var workflowJsonProperty = parentType.GetProperty("WorkflowJson");

                if (workflowJsonProperty != null)
                {
                    var value = workflowJsonProperty.GetValue(ctx.Parent);
                    if (value != null &&
                        !string.IsNullOrWhiteSpace(value.ToString()))
                    {
                        workflowJsonString = value.ToString();
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(workflowJsonString) &&
                !string.IsNullOrWhiteSpace(ctx.WorkflowJson))
            {
                workflowJsonString = ctx.WorkflowJson;
            }

            if (string.IsNullOrWhiteSpace(workflowJsonString) &&
                ctx.Workflow != null)
            {
                workflowJsonString = JsonSerializer.Serialize(
                    ctx.Workflow,
                    new JsonSerializerOptions
                    {
                        WriteIndented = false,
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });
            }

            if (!string.IsNullOrWhiteSpace(workflowJsonString))
            {
                payload.WorkflowJson = workflowJsonString;
            }

            return payload;
        }

        private string SerializePayloadWithObjectWorkflowJson(UpdateWorkflowJsonRequest payload)
        {
            var payloadDict = new Dictionary<string, object>();
            
            payloadDict["id"] = payload.Id;
            
            if (!string.IsNullOrWhiteSpace(payload.WorkflowJson))
            {
                try
                {
                    var workflowObj = JsonSerializer.Deserialize<string>(payload.WorkflowJson);
                    if (workflowObj != null)
                    {
                        payloadDict["workflowJson"] = workflowObj;
                    }
                }
                catch (JsonException ex)
                {
                    throw new InvalidOperationException(
                        $"SaveWorkflowConfigHandler: Invalid workflow JSON format - {ex.Message}");
                }
            }
            
            return JsonSerializer.Serialize(payloadDict, _jsonOptions);
        }
        #endregion
    }
}
