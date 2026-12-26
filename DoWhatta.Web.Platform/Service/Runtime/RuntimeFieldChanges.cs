using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// What a page does when a field changes: the page workflow's "OnFieldChange_&lt;EntityFieldName&gt;" steps, e.g.
    /// <code>{"events":{"OnFieldChange_ApartmentId":[{"action":"callApi","url":"/api/product/x/{{Fields.ApartmentId}}","httpMethod":"GET"}],
    /// "OnFieldChange_EnableEntireWeek":[{"action":"setValue","field":"AvailableDays","value":"Mon,Tue","when":"{{Fields.EnableEntireWeek}} == true"}]}}</code>
    /// </summary>
    public sealed class RuntimeFieldChangePlan
    {
        public IReadOnlyDictionary<string, IReadOnlyList<JsonElement>> Steps { get; private init; } = new Dictionary<string, IReadOnlyList<JsonElement>>();

        public const string Prefix = "OnFieldChange_";

        /// <summary>The plan for a page; null when it has no field-change steps.</summary>
        public static RuntimeFieldChangePlan? For(PageDto page)
        {
            if (string.IsNullOrWhiteSpace(page.WorkflowJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(page.WorkflowJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object || RuntimePageBuilder.Lookup(doc.RootElement, "events") is not { ValueKind: JsonValueKind.Object } events) return null;
                var steps = new Dictionary<string, IReadOnlyList<JsonElement>>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in events.EnumerateObject())
                    if (e.Name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) && e.Value.ValueKind == JsonValueKind.Array)
                        steps[e.Name[Prefix.Length..]] = e.Value.EnumerateArray().Where(s => s.ValueKind == JsonValueKind.Object).Select(s => RuntimeWorkflowSteps.Flatten(s)).ToList();
                return steps.Count == 0 ? null : new RuntimeFieldChangePlan { Steps = steps };
            }
            catch (JsonException) { return null; }
        }
    }

    public interface IRuntimeFieldChanges
    {
        /// <summary>Runs the steps for <paramref name="field"/>, if the plan has any. A failing call leaves the page as it was.</summary>
        Task RunAsync(HiggsDynamicPageModel page, HiggsField field, RuntimeFieldChangePlan plan, RuntimeTemplateValues values, CancellationToken cancellationToken = default);
    }

    public sealed class RuntimeFieldChanges : IRuntimeFieldChanges
    {
        private readonly IProductApiClient _api;
        public RuntimeFieldChanges(IProductApiClient api) => _api = api;

        public async Task RunAsync(HiggsDynamicPageModel page, HiggsField field, RuntimeFieldChangePlan plan, RuntimeTemplateValues values, CancellationToken cancellationToken = default)
        {
            var key = string.IsNullOrWhiteSpace(field.EntityFieldName) ? field.FieldName : field.EntityFieldName;
            if (key == null || !plan.Steps.TryGetValue(key, out var steps)) return;
            foreach (var step in steps)
            {
                var scopes = Scopes(page, values);
                switch ((RuntimeSavePlan.StepName(step)).ToLowerInvariant())
                {
                    case "setvalue" when Str(step, "field") is { } target:
                        if (Str(step, "when") is { } when && !(RuleEvaluator.TryEvaluate(when, scopes, out var holds, out _) && holds)) break;
                        if (Find(page, target) is { } set && set != field)
                            set.Value = step.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.String ? RuleEvaluator.Fill(v.GetString(), scopes) : null;
                        break;
                    case "callapi":
                        await FillFromAsync(page, field, step, scopes, cancellationToken);
                        break;
                }
            }
        }

        // GET the url (every {{value}} in it must exist) and put each property of the object answered in the field of that name.
        private async Task FillFromAsync(HiggsDynamicPageModel page, HiggsField changed, JsonElement step, Dictionary<string, object?> scopes, CancellationToken ct)
        {
            if (!string.Equals(Str(step, "httpMethod") ?? "GET", "GET", StringComparison.OrdinalIgnoreCase) || Str(step, "url") is not { } template) return;
            if (Regex.Matches(template, @"\{\{(.*?)\}\}").Any(m => RuleEvaluator.Resolve(m.Groups[1].Value.Trim(), scopes) is null or "")) return;
            var url = RuleEvaluator.Fill(template, scopes).Trim();
            if (url.Contains("://") || url.StartsWith("//") || url.Contains("{{")) return;
            var result = await _api.GetAsync<JsonElement>(_api.WithProduct(url.TrimStart('/')), ct);
            if (!result.Succeeded || result.Value.ValueKind != JsonValueKind.Object) return;
            foreach (var f in page.EditableFields)
            {
                if (f == changed || string.IsNullOrWhiteSpace(f.EntityFieldName)) continue;
                if (RuntimePageBuilder.Lookup(result.Value, f.EntityFieldName) is not { } value) continue;
                f.Value = Input(f.FieldType, value);
                f.ErrorMessage = null;
            }
        }

        // A time comes as 10:00:00; the time box takes 10:00.
        private static string? Input(HiggsFieldType type, JsonElement value)
            => type == HiggsFieldType.Time && value.ValueKind == JsonValueKind.String && TimeOnly.TryParse(value.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
                ? t.ToString("HH:mm", CultureInfo.InvariantCulture)
                : RuntimePageBuilder.InputValue(type, value);

        private static HiggsField? Find(HiggsDynamicPageModel page, string name)
            => page.EditableFields.FirstOrDefault(f => string.Equals(f.EntityFieldName, name, StringComparison.OrdinalIgnoreCase) || string.Equals(f.FieldName, name, StringComparison.OrdinalIgnoreCase));

        private static Dictionary<string, object?> Scopes(HiggsDynamicPageModel page, RuntimeTemplateValues values)
        {
            var query = values.Query.ToDictionary(kv => kv.Key, kv => (object?)kv.Value, StringComparer.OrdinalIgnoreCase);
            var route = new Dictionary<string, object?>(query, StringComparer.OrdinalIgnoreCase);
            foreach (var kv in values.Route) route[kv.Key] = kv.Value;
            return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Fields"] = new Dictionary<string, object?>(RuntimeFormValues.Read(page, shownOnly: false).Values, StringComparer.OrdinalIgnoreCase),
                ["Route"] = route,
                ["Query"] = query,
            };
        }

        private static string? Str(JsonElement o, string name)
            => RuntimePageBuilder.Lookup(o, name) is { ValueKind: JsonValueKind.String } v && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString()!.Trim() : null;
    }
}
