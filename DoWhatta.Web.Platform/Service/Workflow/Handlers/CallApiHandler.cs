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
    /// <summary>
    /// Handler for "callApi" action type.
    /// Makes HTTP requests to internal or external APIs.
    /// Supports GET, POST, PUT, DELETE methods with parameter resolution.
    /// </summary>
    public class CallApiHandler : IActionHandler
    {
        public string Type => "callApi";

        private readonly IEntitlementService _entitlement;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public CallApiHandler(IEntitlementService entitlement)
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
                    "CallApiHandler: Action parameters are required.");

            // Extract configuration
            var mode = GetParameter(action, "mode") ?? "internal";
            var method = GetParameter(action, "method")?.ToUpper() ?? "GET";
            var url = GetParameter(action, "url");
            var use = GetParameter(action, "use");

            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException(
                    "CallApiHandler: 'url' parameter is required.");

            // Resolve URL parameters
            var resolvedUrl = ResolveUrlParameters(action, url, ctx);

            Console.WriteLine($"CallApiHandler: {method} {resolvedUrl} (mode: {mode})");

            // Execute API call based on method
            object? responseData = null;

            switch (method)
            {
                case "GET":
                    responseData = await ExecuteGetAsync(resolvedUrl);
                    break;

                case "POST":
                    var payload = BuildPayload(action, ctx);
                    var payloadJson = JsonSerializer.Serialize(payload, _jsonOptions);
                    Console.WriteLine($"CallApiHandler: Payload - {payloadJson}");

                    responseData = await ExecutePostAsync(resolvedUrl, payloadJson);
                    break;

                case "DELETE":
                    // DELETE typically doesn't return data, but we'll support it
                    responseData = await ExecuteDeleteAsync(resolvedUrl);
                    break;

                default:
                    throw new InvalidOperationException(
                        $"CallApiHandler: Unsupported HTTP method '{method}'.");
            }

            Console.WriteLine($"CallApiHandler: API call completed successfully");

            // Store result if "use" parameter is specified
            if (!string.IsNullOrWhiteSpace(use) && responseData != null)
            {
                // Store in context for later use
                StoreResult(ctx, use, responseData);
                Console.WriteLine($"CallApiHandler: Result stored with key '{use}'");
            }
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
                                resolvedUrl = resolvedUrl.Replace(
                                    $"{{{param.Key}}}",
                                    fieldValue.ToString(),
                                    StringComparison.OrdinalIgnoreCase);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"CallApiHandler: URL resolve error - {ex.Message}");
                }
            }

            return resolvedUrl;
        }

        private Dictionary<string, object> BuildPayload<TSelected, TParent, TChild>(
            WorkflowAction action,
            WorkflowContext<TSelected, TParent, TChild> ctx)
        {
            var payload = new Dictionary<string, object>();

            // Check for custom payload source
            var payloadSource = GetParameter(action, "payloadSource");

            if (string.IsNullOrWhiteSpace(payloadSource))
            {
                // No payload source specified - return empty payload
                return payload;
            }

            if (payloadSource.Equals("Parent", StringComparison.OrdinalIgnoreCase))
            {
                // Use parent object as payload source
                if (ctx.Parent != null)
                {
                    var parentJson = JsonSerializer.Serialize(ctx.Parent, _jsonOptions);
                    var parentDict = JsonSerializer.Deserialize<Dictionary<string, object>>(parentJson);
                    if (parentDict != null)
                    {
                        payload = parentDict;
                    }
                }
            }
            else if (payloadSource.Equals("Field", StringComparison.OrdinalIgnoreCase))
            {
                // Build payload from fields
                if (ctx.Children is IEnumerable<HiggsField> fields)
                {
                    foreach (var field in fields)
                    {
                        if (!string.IsNullOrWhiteSpace(field.EntityFieldName))
                        {
                            payload[field.EntityFieldName] = field.Value ?? string.Empty;
                        }
                    }
                }
            }

            // Check for custom payload mapping
            if (action.Parameters.TryGetValue("payloadMap", out var payloadMapObj))
            {
                try
                {
                    var payloadMapJson = JsonSerializer.Serialize(payloadMapObj);
                    var payloadMap = JsonSerializer.Deserialize<Dictionary<string, string>>(
                        payloadMapJson,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (payloadMap != null && ctx.Children is IEnumerable<HiggsField> fields)
                    {
                        payload.Clear(); // Replace with mapped values
                        
                        foreach (var map in payloadMap)
                        {
                            var field = fields.FirstOrDefault(f =>
                                !string.IsNullOrWhiteSpace(f.EntityFieldName) &&
                                f.EntityFieldName.Equals(map.Value, StringComparison.OrdinalIgnoreCase));

                            if (field != null)
                            {
                                payload[map.Key] = field.Value ?? string.Empty;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"CallApiHandler: PayloadMap error - {ex.Message}");
                }
            }

            return payload;
        }

        #endregion

        #region API Execution

        private async Task<object?> ExecuteGetAsync(string url)
        {
            try
            {
                var response = await _entitlement.GetWorkflowAsync(url);
                return response;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"CallApiHandler: GET request failed - {ex.Message}", ex);
            }
        }

        private async Task<object?> ExecutePostAsync(string url, string payloadJson)
        {
            try
            {
                var response = await _entitlement.PostWorkflowAsync<object>(url, payloadJson);
                
                Console.WriteLine($"CallApiHandler: POST response - IsSuccessful: {response.IsSuccessful}, ResponseCode: {response.ResponseCode}");
                
                if (response == null)
                    throw new InvalidOperationException("CallApiHandler: POST request returned null response");
                
                // Consider response successful if IsSuccessful=true OR ResponseCode is 2xx
                bool isSuccess = response.IsSuccessful || (response.ResponseCode >= 200 && response.ResponseCode < 300);
                
                if (!isSuccess)
                {
                    var errorMsg = response.ToError() ?? $"HTTP {response.ResponseCode}";
                    Console.WriteLine($"CallApiHandler: POST failed - {errorMsg}");
                    throw new InvalidOperationException($"CallApiHandler: POST request failed - {errorMsg}");
                }

                Console.WriteLine($"CallApiHandler: POST succeeded - returning data");
                return response.Data;
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"CallApiHandler: POST exception - {ex.GetType().Name}: {ex.Message}");
                throw new InvalidOperationException(
                    $"CallApiHandler: POST request failed - {ex.Message}", ex);
            }
        }

        private async Task<object?> ExecuteDeleteAsync(string url)
        {
            try
            {
                // Note: _entitlement doesn't have a DeleteWorkflowAsync method yet
                // You may need to add it to IEntitlementService if DELETE is needed
                throw new NotImplementedException(
                    "CallApiHandler: DELETE method not yet implemented in EntitlementService");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"CallApiHandler: DELETE request failed - {ex.Message}", ex);
            }
        }

        private void StoreResult<TSelected, TParent, TChild>(
            WorkflowContext<TSelected, TParent, TChild> ctx,
            string key,
            object? value)
        {
            if (value == null)
                return;

            Console.WriteLine($"CallApiHandler: Storing result with key '{key}'");
            ctx.Items[key] = value;
        }

        #endregion
    }
}
