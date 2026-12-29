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
    /// "list.viewAll.style":"button" draws that link as a button (an "Add" button beside the title); without it, a plain link.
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

        /// <summary>What a card shows in place of a blank title (list.untitledText), e.g. "Name not added yet"; null keeps the dash.</summary>
        public string? UntitledText { get; private init; }
        /// <summary>Show the Refresh button: true / false from metadata ("list.refresh"), or null for the default (shown for loaded lists).</summary>
        public bool? Refresh { get; private init; }
        /// <summary>A link beside the list's title to its full page ("list.viewAll": {"label","route"}); the label defaults to "View all".</summary>
        public string? ViewAllRoute { get; private init; }
        public string? ViewAllLabel { get; private init; }
        /// <summary>True when "list.viewAll.style" is "button": the link is drawn as a button (e.g. "Add Field Partner"). Off by default.</summary>
        public bool ViewAllAsButton { get; private init; }

        /// <summary>
        /// Tabs over the list ("list.tabs"), each showing the rows that match it, e.g.
        /// [{"label":"Today","field":"scheduledDate","date":"today","except":{"status":"Completed"}},
        ///  {"label":"Upcoming","field":"scheduledDate","date":"upcoming","except":{"status":"Completed"}},
        ///  {"label":"Completed","field":"status","values":["Completed"]}].
        /// "values": the field is one of these (case ignored). "date": the field's date is "today", "upcoming" (after today)
        /// or "past" (before today). "except": leave out rows with these values. A tab with none of these shows every row.
        /// </summary>
        public List<ListTab> Tabs { get; private init; } = new();

        public sealed record ListTab(string Label, string? Field, HashSet<string>? Values, string? Date, Dictionary<string, string> Except)
        {
            /// <summary>Whether this row belongs in the tab; today is the day the date is compared with.</summary>
            public bool Matches(JsonElement row, DateTime today)
            {
                if (Except.Any(e => string.Equals(Text(RuntimePageBuilder.Lookup(row, e.Key)), e.Value, StringComparison.OrdinalIgnoreCase))) return false;
                if (Field == null) return true;
                var value = Text(RuntimePageBuilder.Lookup(row, Field));
                if (Values != null && (value == null || !Values.Contains(value.Trim()))) return false;
                if (Date != null)
                {
                    if (!DateTime.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var when)) return false;
                    var day = when.Date;
                    return Date switch { "today" => day == today.Date, "upcoming" => day > today.Date, "past" => day < today.Date, _ => false };
                }
                return true;
            }
        }

        /// <summary>
        /// Drop-down filters above the list ("list.filters"), e.g. [{"label":"Type","field":"taskType"},{"label":"Partner","field":"assignedTo"}].
        /// Each offers the values its field holds in the loaded rows, plus "All"; a filter without a label or field is skipped. Off by default.
        /// </summary>
        public List<ListFilter> Filters { get; private init; } = new();

        public sealed record ListFilter(string Label, string Field);

        /// <summary>
        /// Detail lines on each list card ("list.lines"), under the title in place of the single line of values, e.g.
        /// [{"fields":["address"],"icon":"map-marker-alt"},{"fields":["scheduledDate","taskType"],"icon":"calendar-alt"}].
        /// "fields" are the section's field keys (entity field names), joined on one line; "icon" is a Font Awesome name. Off by default.
        /// </summary>
        public List<CardLine> Lines { get; private init; } = new();

        public sealed record CardLine(List<string> Fields, string? Icon);

        private static List<ListFilter> ParseFilters(JsonElement root)
        {
            var filters = new List<ListFilter>();
            if (RuntimePageBuilder.Lookup(root, "list.filters") is not { ValueKind: JsonValueKind.Array } list) return filters;
            foreach (var f in list.EnumerateArray())
                if (Str(f, "label") is { } label && !string.IsNullOrWhiteSpace(label) && Str(f, "field") is { } field && !string.IsNullOrWhiteSpace(field))
                    filters.Add(new ListFilter(label.Trim(), field.Trim()));
            return filters;
        }

        private static List<CardLine> ParseLines(JsonElement root)
        {
            var lines = new List<CardLine>();
            if (RuntimePageBuilder.Lookup(root, "list.lines") is not { ValueKind: JsonValueKind.Array } list) return lines;
            foreach (var l in list.EnumerateArray())
            {
                if (RuntimePageBuilder.Lookup(l, "fields") is not { ValueKind: JsonValueKind.Array } fs) continue;
                var fields = fs.EnumerateArray().Select(v => Text(v)?.Trim()).Where(v => !string.IsNullOrEmpty(v)).Select(v => v!).ToList();
                if (fields.Count == 0) continue;
                // Only a plain icon name, so metadata can't add other classes: letters, digits and dashes.
                var icon = Str(l, "icon") is { } i && i.Length <= 40 && i.All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '-') ? i.ToLowerInvariant() : null;
                lines.Add(new CardLine(fields, icon));
            }
            return lines;
        }

        private static readonly HashSet<string> DateTabs = new(StringComparer.OrdinalIgnoreCase) { "today", "upcoming", "past" };

        private static List<ListTab> ParseTabs(JsonElement root)
        {
            var tabs = new List<ListTab>();
            if (RuntimePageBuilder.Lookup(root, "list.tabs") is not { ValueKind: JsonValueKind.Array } list) return tabs;
            foreach (var t in list.EnumerateArray())
            {
                if (Str(t, "label") is not { } label || string.IsNullOrWhiteSpace(label)) continue;
                HashSet<string>? values = null;
                if (RuntimePageBuilder.Lookup(t, "values") is { ValueKind: JsonValueKind.Array } vs)
                    values = new HashSet<string>(vs.EnumerateArray().Select(v => Text(v)?.Trim()).OfType<string>(), StringComparer.OrdinalIgnoreCase);
                var date = Str(t, "date") is { } d && DateTabs.Contains(d) ? d.ToLowerInvariant() : null;
                var except = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (RuntimePageBuilder.Lookup(t, "except") is { ValueKind: JsonValueKind.Object } ex)
                    foreach (var p in ex.EnumerateObject()) except[p.Name] = Text(p.Value) ?? "";
                var field = Str(t, "field");
                // A field with nothing to test it against means nothing; the tab then shows every row (but for except).
                tabs.Add(new ListTab(label.Trim(), values != null || date != null ? field : null, values, date, except));
            }
            return tabs;
        }

        public sealed record RowAction(string Key, string Label, string Method, string Url, JsonElement? Body, string? Confirm, Dictionary<string, string> HideWhen, string? Style = null, string? Href = null);

        // hideWhen: one value, or a list of values (any of them hides the button).
        private static Dictionary<string, string> HideOf(JsonElement a)
        {
            var hide = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (RuntimePageBuilder.Lookup(a, "hideWhen") is { ValueKind: JsonValueKind.Object } h)
                foreach (var p in h.EnumerateObject())
                    hide[p.Name] = p.Value.ValueKind == JsonValueKind.Array ? string.Join("\n", p.Value.EnumerateArray().Select(v => Text(v) ?? "")) : Text(p.Value) ?? "";
            return hide;
        }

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
                        if (Str(a, "href") is { } link && Str(a, "label") is { } linkLabel)
                        {
                            // A link button: opens an address (https, tel or geo; see RuntimeLinkRules) and sends nothing.
                            actions.Add(new RowAction(Str(a, "key") ?? $"action{i}", linkLabel, "GET", "", null, null, HideOf(a),
                                Str(a, "style") is { } ls && Styles.Contains(ls) ? ls.ToLowerInvariant() : null, link));
                            continue;
                        }
                        if (Str(a, "url") is not { } url || Str(a, "label") is not { } label || !Methods.Contains(method)) continue;
                        var hide = HideOf(a);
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
                var viewButton = viewAll is { ValueKind: JsonValueKind.Object } vs && string.Equals(Str(vs, "style"), "button", StringComparison.OrdinalIgnoreCase);
                var empty = RuntimePageBuilder.Lookup(root, "list.emptyText") is { ValueKind: JsonValueKind.String } e && !string.IsNullOrWhiteSpace(e.GetString()) ? e.GetString()!.Trim() : null;
                var untitled = RuntimePageBuilder.Lookup(root, "list.untitledText") is { ValueKind: JsonValueKind.String } ut && !string.IsNullOrWhiteSpace(ut.GetString()) ? ut.GetString()!.Trim() : null;
                var tabs = ParseTabs(root);
                return new RuntimeListRules { RowRoute = route, Tabs = tabs, Filters = ParseFilters(root), Lines = ParseLines(root), Actions = actions, Search = search, EmptyText = empty, UntitledText = untitled, Refresh = refresh, ViewAllRoute = viewRoute, ViewAllLabel = viewRoute == null ? null : viewLabel ?? "View all", ViewAllAsButton = viewRoute != null && viewButton };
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
                if (a.HideWhen.Any(h => Text(RuntimePageBuilder.Lookup(row, h.Key)) is { } shown && h.Value.Split('\n').Contains(shown, StringComparer.OrdinalIgnoreCase))) continue;
                if (a.Href != null)
                {
                    // A link button: the address with the row's values filled in, shown only when every value exists and the result is a safe address.
                    var href = RuntimeUrlTemplate.Resolve(a.Href, rowValues, out _) is { } filled ? RuntimeLinkRules.Safe(filled) : null;
                    if (href != null) result.Add(new HiggsItemAction { Key = a.Key, Label = a.Label, Method = "GET", Href = href, Style = a.Style });
                    continue;
                }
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
