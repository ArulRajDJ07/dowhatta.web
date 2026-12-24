using System.Text.Json;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// What a list section's rows can do, read from its workflowJson next to OnLoad:
    /// <code>
    /// {"events":{"OnLoad":[…],"OnRowClick":[{"action":"navigate","route":"tasks/detail?id={{Row.id}}"}]},
    ///  "rowActions":[{"key":"done","label":"Mark done","httpMethod":"PATCH","url":"/api/product/partnertask/{{Row.id}}/status",
    ///                 "body":{"status":"Completed"},"confirm":"Mark this task done?","hideWhen":{"status":"Completed"},
    ///                 "style":"success"}],
    ///  "list":{"search":true,"emptyText":"No tasks today","refresh":false,"viewAll":{"label":"View all","route":"tasks"}}}
    /// </code>
    /// "style" is optional: "success" (green) or "danger" (red), drawn in the theme's colours; anything else is the usual button.
    /// {{Row.x}} is the row's own value (any {{…}} OnLoad allows works too). A row whose values a rule needs but
    /// doesn't have gets no link or no button for it. Nothing here is specific to one product.
    /// </summary>
    public sealed class RuntimeListRules
    {
        private static readonly HashSet<string> Methods = new(StringComparer.OrdinalIgnoreCase) { "POST", "PUT", "PATCH", "DELETE" };
        private static readonly HashSet<string> Styles = new(StringComparer.OrdinalIgnoreCase) { "success", "danger" };

        public string? RowRoute { get; private init; }
        public List<RowAction> Actions { get; private init; } = new();
        /// <summary>Show a search box: true / false from metadata, or null to decide by list length.</summary>
        public bool? Search { get; private init; }
        /// <summary>What an empty list says, from metadata ("list.emptyText"), or null for the default.</summary>
        public string? EmptyText { get; private init; }
        /// <summary>Show the Refresh button: true / false from metadata ("list.refresh"), or null for the default (shown for loaded lists).</summary>
        public bool? Refresh { get; private init; }
        /// <summary>A link beside the list's title to its full page ("list.viewAll": {"label","route"}); the label defaults to "View all".</summary>
        public string? ViewAllRoute { get; private init; }
        public string? ViewAllLabel { get; private init; }

        public sealed record RowAction(string Key, string Label, string Method, string Url, JsonElement? Body, string? Confirm, Dictionary<string, string> HideWhen, string? Style = null);

        public static readonly RuntimeListRules None = new();

        public static RuntimeListRules Parse(string? workflowJson)
        {
            if (string.IsNullOrWhiteSpace(workflowJson)) return None;
            try
            {
                using var doc = JsonDocument.Parse(workflowJson);
                var root = doc.RootElement;
                string? route = null;
                if (RuntimePageBuilder.Lookup(root, "events.OnRowClick") is { ValueKind: JsonValueKind.Array } clicks)
                    route = clicks.EnumerateArray().Where(s => Str(s, "action") == "navigate").Select(s => Str(s, "route")).FirstOrDefault(r => !string.IsNullOrWhiteSpace(r));

                var actions = new List<RowAction>();
                if (RuntimePageBuilder.Lookup(root, "rowActions") is { ValueKind: JsonValueKind.Array } list)
                {
                    var i = 0;
                    foreach (var a in list.EnumerateArray())
                    {
                        i++;
                        var method = Str(a, "httpMethod") ?? "POST";
                        if (Str(a, "url") is not { } url || Str(a, "label") is not { } label || !Methods.Contains(method)) continue;
                        var hide = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        if (RuntimePageBuilder.Lookup(a, "hideWhen") is { ValueKind: JsonValueKind.Object } h)
                            foreach (var p in h.EnumerateObject()) hide[p.Name] = Text(p.Value) ?? "";
                        actions.Add(new RowAction(Str(a, "key") ?? $"action{i}", label, method.ToUpperInvariant(), url,
                            RuntimePageBuilder.Lookup(a, "body")?.Clone(), Str(a, "confirm"), hide,
                            Str(a, "style") is { } style && Styles.Contains(style) ? style.ToLowerInvariant() : null));
                    }
                }

                bool? search = RuntimePageBuilder.Lookup(root, "list.search") is { ValueKind: JsonValueKind.True or JsonValueKind.False } s ? s.GetBoolean() : null;
                bool? refresh = RuntimePageBuilder.Lookup(root, "list.refresh") is { ValueKind: JsonValueKind.True or JsonValueKind.False } rf ? rf.GetBoolean() : null;
                var viewAll = RuntimePageBuilder.Lookup(root, "list.viewAll");
                var viewRoute = viewAll is { ValueKind: JsonValueKind.Object } va ? Str(va, "route") : null;
                var viewLabel = viewAll is { ValueKind: JsonValueKind.Object } vl ? Str(vl, "label") : null;
                var empty = RuntimePageBuilder.Lookup(root, "list.emptyText") is { ValueKind: JsonValueKind.String } e && !string.IsNullOrWhiteSpace(e.GetString()) ? e.GetString()!.Trim() : null;
                return new RuntimeListRules { RowRoute = route, Actions = actions, Search = search, EmptyText = empty, Refresh = refresh, ViewAllRoute = viewRoute, ViewAllLabel = viewRoute == null ? null : viewLabel ?? "View all" };
            }
            catch (JsonException) { return None; }
        }

        /// <summary>The /app address a tap on this row opens, or null.</summary>
        public string? RowHref(JsonElement row, RuntimeTemplateValues values)
        {
            if (RowRoute == null) return null;
            var route = RuntimeUrlTemplate.Resolve(RowRoute, values with { Row = row }, out _);
            if (route == null || route.Contains("://") || route.StartsWith("//")) return null;
            return "/app/" + route.TrimStart('/');
        }

        /// <summary>This row's buttons, with their requests filled in.</summary>
        public List<HiggsItemAction> ActionsFor(JsonElement row, RuntimeTemplateValues values)
        {
            var rowValues = values with { Row = row };
            var result = new List<HiggsItemAction>();
            foreach (var a in Actions)
            {
                if (a.HideWhen.Any(h => string.Equals(Text(RuntimePageBuilder.Lookup(row, h.Key)), h.Value, StringComparison.OrdinalIgnoreCase))) continue;
                var url = RuntimeUrlTemplate.Resolve(a.Url, rowValues, out _);
                if (url == null || url.Contains("://") || url.StartsWith("//")) continue;
                string? body = null;
                if (a.Body is { } b)
                {
                    body = RuntimeUrlTemplate.FillJson(b, rowValues, out var missing);
                    if (missing != null) continue;
                }
                result.Add(new HiggsItemAction { Key = a.Key, Label = a.Label, Method = a.Method, Url = url, BodyJson = body, Confirm = a.Confirm, Style = a.Style });
            }
            return result;
        }

        private static string? Str(JsonElement e, string name) => RuntimePageBuilder.Lookup(e, name) is { ValueKind: JsonValueKind.String } v ? v.GetString() : null;

        internal static string? Text(JsonElement? e) => e switch
        {
            null => null,
            { ValueKind: JsonValueKind.String } s => s.GetString(),
            { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined or JsonValueKind.Object or JsonValueKind.Array } => null,
            { } v => v.GetRawText(),
        };
    }
}
