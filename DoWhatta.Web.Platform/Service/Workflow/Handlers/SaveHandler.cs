using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Workflow.Handlers
{
    /// <summary>
    /// Generic Save handler that posts data via EntitlementService.
    /// URL, parameters and payload source are supplied from workflow config.
    /// </summary>
    public class SaveHandler : IActionHandler
    {
        public string Type => "Save";

        private readonly IEntitlementService _entitlement;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNamingPolicy = null, // DO NOT rely on this for dictionary keys
            WriteIndented = false
        };

        public SaveHandler(IEntitlementService entitlement)
        {
            _entitlement = entitlement;
        }

        public async Task HandleAsync<TSelected, TParent, TChild>(
            WorkflowAction action,
            WorkflowContext<TSelected, TParent, TChild> ctx)
        {
            if (ctx == null)
                throw new ArgumentNullException(nameof(ctx));

            if (ctx.Parent is not PageSectionsResponceDTO section)
                throw new InvalidOperationException(
                    "SaveHandler: Parent must be PageSectionsResponceDTO.");

            if (ctx.Children is not IEnumerable<HiggsField> fields)
                throw new InvalidOperationException(
                    "SaveHandler: Children must be IEnumerable<HiggsField>.");

            if (string.IsNullOrWhiteSpace(section.SaveConfigJson))
                throw new InvalidOperationException(
                    "SaveHandler: SaveConfigJson missing.");

            // FIXED: Remove bad single-quote logic
            var raw = section.SaveConfigJson.Trim();

            var cfg = JsonSerializer.Deserialize<SaveCfg>(
                raw,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (cfg == null)
                throw new InvalidOperationException(
                    "SaveHandler: Invalid SaveConfigJson.");

            if (string.IsNullOrWhiteSpace(cfg.Url))
                throw new InvalidOperationException(
                    "SaveHandler: SaveConfigJson missing Url.");

            // -------------------------------------------------
            // Resolve URL parameters
            // -------------------------------------------------
            var resolvedUrl = cfg.Url;

            if (cfg.Parameters != null && cfg.Parameters.Count > 0)
            {
                var isStaticMode = string.Equals(
                    cfg.ParameterBinding,
                    "static",
                    StringComparison.OrdinalIgnoreCase);

                foreach (var param in cfg.Parameters)
                {
                    object? paramValue = null;

                    if (isStaticMode)
                    {
                        paramValue = param.Value;
                    }
                    else
                    {
                        var field = fields
                            .FirstOrDefault(f =>
                                !string.IsNullOrWhiteSpace(f.EntityFieldName) &&
                                f.EntityFieldName.Equals(
                                    param.Value,
                                    StringComparison.OrdinalIgnoreCase));

                        if (field == null)
                            throw new InvalidOperationException(
                                $"SaveHandler: URL parameter '{param.Key}' not found in fields (field: '{param.Value}').");

                        paramValue = field.Value;
                    }

                    if (paramValue == null)
                        throw new InvalidOperationException(
                            $"SaveHandler: URL parameter '{param.Key}' has null value.");

                    resolvedUrl = resolvedUrl.Replace(
                        $"{{{param.Key}}}",
                        paramValue.ToString(),
                        StringComparison.OrdinalIgnoreCase);
                }
            }

            // -------------------------------------------------
            // Build Payload
            // -------------------------------------------------
            var payload = new Dictionary<string, object?>(
                StringComparer.OrdinalIgnoreCase);

            if (string.Equals(cfg.Mode, "external", StringComparison.OrdinalIgnoreCase))
            {
                if (cfg.PayloadMap == null || cfg.PayloadMap.Count == 0)
                    throw new InvalidOperationException(
                        "SaveHandler: External mode requires payloadMap.");

                foreach (var map in cfg.PayloadMap)
                {
                    var value = fields
                        .FirstOrDefault(f =>
                            !string.IsNullOrWhiteSpace(f.EntityFieldName) &&
                            f.EntityFieldName.Equals(
                                map.Value,
                                StringComparison.OrdinalIgnoreCase))
                        ?.Value;

                    payload[ToCamelCase(map.Key)] = NormalizeValue(value);
                }
            }
            else
            {
                foreach (var field in fields)
                {
                    if (string.IsNullOrWhiteSpace(field.EntityFieldName))
                        continue;

                    payload[ToCamelCase(field.EntityFieldName)] =
                        NormalizeValue(field.Value);
                }
            }

            var payloadJson = JsonSerializer.Serialize(payload, _jsonOptions);

            var response = await _entitlement
                .PostWorkflowAsync<object>(resolvedUrl, payloadJson);

            if (!response.IsSuccessful)
            {
                var errorMsg = response.ToError();
                var detailedError = string.IsNullOrWhiteSpace(errorMsg)
                    ? $"SaveHandler: POST failed with status code {response.ResponseCode}"
                    : $"SaveHandler: POST failed - {errorMsg}";
                
                throw new InvalidOperationException(detailedError);
            }
        }

        // -------------------------------------------------
        // Normalize string values → real JSON types
        // -------------------------------------------------
        private static object? NormalizeValue(object? value)
        {
            if (value == null)
                return null;

            if (value is bool or int or long or double or decimal)
                return value;

            if (value is string s)
            {
                if (bool.TryParse(s, out var b))
                    return b;

                if (int.TryParse(s, out var i))
                    return i;

                if (long.TryParse(s, out var l))
                    return l;

                if (double.TryParse(s, out var d))
                    return d;

                if (string.Equals(s, "null", StringComparison.OrdinalIgnoreCase))
                    return null;

                return s;
            }

            return value;
        }

        // -------------------------------------------------
        // Convert PascalCase → camelCase
        // -------------------------------------------------
        private static string ToCamelCase(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            if (char.IsLower(input[0]))
                return input;

            return char.ToLowerInvariant(input[0]) + input.Substring(1);
        }
    }

    // -----------------------------------------
    // SaveConfig model
    // -----------------------------------------
    public sealed class SaveCfg
    {
        public string? Mode { get; set; }
        public string? Url { get; set; }
        public string? HttpMethod { get; set; }
        public string? PayloadSource { get; set; }
        public Dictionary<string, string>? PayloadMap { get; set; }
        public string? ParameterBinding { get; set; }
        public Dictionary<string, string>? Parameters { get; set; }
    }
}