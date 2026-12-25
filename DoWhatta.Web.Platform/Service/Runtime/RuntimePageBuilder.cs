using System.Globalization;
using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using Higgs.Blazor;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// What a section's OnLoad calls returned. Node is null when there is no data; Error says why the section
    /// couldn't load (a failed call, or a URL value the address doesn't give), and is shown in the section.
    /// </summary>
    public sealed record RuntimeSectionData(bool IsList, JsonElement? Node, string? Error = null);

    /// <summary>The GET a section's workflow makes when the page opens (events.OnLoad[], action callApi).</summary>
    public sealed record RuntimeOnLoadCall(string Url, string? ResultPath, string? BindAs)
    {
        public bool IsList => string.Equals(BindAs, "list", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Turns a published snapshot page and its loaded data into the model HiggsDynamicPage draws, for every product.
    /// A section is:
    /// - a list, when its OnLoad call binds a list, or when it has no call and every field is a read-only input
    ///   (the fields then name the columns);
    /// - a record of read-only values, when its OnLoad call binds one object;
    /// - otherwise a form: inputs through HiggsFormBuilder, display fields (Label, Button, ProgressBar, read-only Map) as values; an editable Map is the location picker.
    /// </summary>
    public static class RuntimePageBuilder
    {
        private static bool IsDisplay(HiggsFieldType type, bool readOnly = true)
            => type is HiggsFieldType.Label or HiggsFieldType.Button or HiggsFieldType.Link or HiggsFieldType.ProgressBar
               || (type is HiggsFieldType.Map && readOnly);   // an editable Map is the location picker, an input

        /// <summary>The page's visible sections in display order.</summary>
        public static IEnumerable<SectionDto> Sections(PageDto page) => page.Sections.Where(s => s.IsVisible).OrderBy(s => s.DisplayOrder);

        /// <summary>Address of an in-app page, keeping the platform: "tasks" -> "/app/tasks".</summary>
        public static string? Href(string? route, string platform)
            => RuntimeRoutes.Normalize(route) is { } r
                ? "/app/" + r + (string.Equals(platform, "Portal", StringComparison.OrdinalIgnoreCase) ? "?platform=Portal" : "")
                : null;

        public static HiggsDynamicPageModel Build(RuntimePageRef match, string? snapshotVersion, string platform,
            IReadOnlyDictionary<long, RuntimeSectionData>? data = null, bool canEdit = true, RuntimeTemplateValues? values = null)
        {
            var model = new HiggsDynamicPageModel
            {
                Title = match.Page.Name ?? "",
                Subtitle = string.IsNullOrWhiteSpace(snapshotVersion) ? match.Feature.Name : $"{match.Feature.Name} · snapshot v{snapshotVersion}",
            };
            foreach (var section in Sections(match.Page))
            {
                RuntimeSectionData? bound = null;
                data?.TryGetValue(section.SectionId, out bound);
                model.Sections.Add(BuildSection(section, bound, platform, canEdit, values ?? RuntimeTemplateValues.For(null, null, DateTimeOffset.UtcNow)));
            }
            if (!canEdit)
            {
                // View only: the same layout, every input locked, and no Save.
                model.Action = HiggsActionType.View;
                foreach (var field in model.Sections.SelectMany(s => s.Cells).Select(c => c.Field).OfType<HiggsField>())
                    field.IsReadOnly = true;
            }
            model.Stepped = FormSteps(match.Page.WorkflowJson);
            model.FieldCheck = RuntimeValidation.Check;
            model.FieldCondition = RuntimeConditions.For(model, values ?? RuntimeTemplateValues.For(null, null, DateTimeOffset.UtcNow));
            RuntimeConditions.DropHiddenDisplayValues(model, values ?? RuntimeTemplateValues.For(null, null, DateTimeOffset.UtcNow));
            model.MarkClean();
            return model;
        }

        /// <summary>A page whose workflowJson says {"form":{"steps":true}} is filled one section at a time.</summary>
        public static bool FormSteps(string? workflowJson)
        {
            if (string.IsNullOrWhiteSpace(workflowJson)) return false;
            try
            {
                using var doc = JsonDocument.Parse(workflowJson);
                return doc.RootElement.ValueKind == JsonValueKind.Object && Lookup(doc.RootElement, "form.steps") is { ValueKind: JsonValueKind.True };
            }
            catch (JsonException) { return false; }
        }

        /// <summary>
        /// How a section sits on the page, from its workflowJson:
        /// {"section":{"cssClass":"konnet-stat-tiles","width":"half","rows":2}}. cssClass: extra classes a product's CSS can
        /// style (letters, digits, "-" and "_" only; anything else is dropped). width "half": half the page on wide screens,
        /// so two such sections sit side by side; rows: how many half sections it runs beside (1 to 6). Nothing here is
        /// specific to one product; a section without "section" is drawn as before.
        /// </summary>
        public static (string? CssClass, bool Half, int Rows) SectionLayout(string? workflowJson)
        {
            if (string.IsNullOrWhiteSpace(workflowJson)) return (null, false, 1);
            try
            {
                using var doc = JsonDocument.Parse(workflowJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object || Lookup(doc.RootElement, "section") is not { ValueKind: JsonValueKind.Object } s)
                    return (null, false, 1);
                var classes = Str(s, "cssClass")?.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Where(c => c.Length <= 60 && c.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_')).ToList();
                var half = string.Equals(Str(s, "width"), "half", StringComparison.OrdinalIgnoreCase);
                var rows = Lookup(s, "rows") is { ValueKind: JsonValueKind.Number } r && r.TryGetInt32(out var n) ? Math.Clamp(n, 1, 6) : 1;
                return (classes is { Count: > 0 } ? string.Join(' ', classes) : null, half, half ? rows : 1);
            }
            catch (JsonException) { return (null, false, 1); }
        }

        private static HiggsDynamicSection BuildSection(SectionDto section, RuntimeSectionData? bound, string platform, bool canEdit, RuntimeTemplateValues values)
        {
            var fields = section.Fields.Where(f => f.IsVisible && f.IsActive).ToHiggsFields(section.SectionId);
            var result = new HiggsDynamicSection { SectionId = section.SectionId, Title = section.Name ?? "", Description = section.Description, Template = TemplateOf(section.LayoutTemplate), Error = bound?.Error };
            (result.CssClass, result.Half, result.Rows) = SectionLayout(section.WorkflowJson);

            var columnsOnly = bound == null && fields.Count > 0 && fields.All(f => f.IsReadOnly && !IsDisplay(f.FieldType, f.IsReadOnly));
            if (bound is { IsList: true } || columnsOnly)
            {
                result.IsList = true;
                // A Map field in a list is one map for the whole list, not a column.
                if (fields.FirstOrDefault(f => f.FieldType == HiggsFieldType.Map) is { } map)
                {
                    fields = fields.Where(f => f.FieldType != HiggsFieldType.Map).ToList();
                    result.MapOnly = fields.Count == 0;
                    if (bound?.Node is { } pinRows) result.Markers = RuntimeMapPins.For(pinRows, map, fields);
                }
                result.Columns = fields.Select(f => f.DisplayName).ToList();
                var rules = RuntimeListRules.Parse(section.WorkflowJson);
                result.EmptyText = rules.EmptyText ?? DefaultEmptyText(section.EntityName);
                result.UntitledText = rules.UntitledText;
                if (!result.MapOnly && bound?.Node is { ValueKind: JsonValueKind.Array } rows)
                {
                    // Row taps and row buttons from the section's workflow; a view-only page gets no buttons.
                    var portal = string.Equals(platform, "Portal", StringComparison.OrdinalIgnoreCase);
                    foreach (var r in rows.EnumerateArray())
                    {
                        result.Items.Add(fields.Select(f => ValueCell(f, r, platform)).ToList());
                        var href = r.ValueKind == JsonValueKind.Object ? rules.RowHref(r, values) : null;
                        result.ItemHrefs.Add(href != null && portal ? href + (href.Contains('?') ? "&" : "?") + "platform=Portal" : href);
                        result.ItemActions.Add(canEdit && r.ValueKind == JsonValueKind.Object ? rules.ActionsFor(r, values) : new());
                    }
                    result.Searchable = rules.Search ?? result.Items.Count > 5;
                    // Tabs from the metadata, each holding the rows (by index) that match it.
                    var today = TimeZoneInfo.ConvertTime(values.Now, RuntimeDisplayFormat.Zone).Date;
                    var rowList = rows.EnumerateArray().ToList();
                    result.Tabs = rules.Tabs.Select(t => new HiggsListTab
                    {
                        Label = t.Label,
                        Items = Enumerable.Range(0, rowList.Count).Where(i => rowList[i].ValueKind == JsonValueKind.Object && t.Matches(rowList[i], today)).ToList(),
                    }).ToList();
                    // Drop-down filters: the values each field holds in these rows, in first-seen order, with the rows holding each.
                    result.Filters = rules.Filters.Select(fl =>
                    {
                        var options = new List<HiggsListFilterOption>();
                        for (var i = 0; i < rowList.Count; i++)
                        {
                            if (rowList[i].ValueKind != JsonValueKind.Object) continue;
                            var text = RuntimeListRules.Text(Lookup(rowList[i], fl.Field))?.Trim();
                            if (string.IsNullOrEmpty(text)) continue;
                            var option = options.FirstOrDefault(o => string.Equals(o.Value, text, StringComparison.OrdinalIgnoreCase));
                            if (option == null) options.Add(option = new HiggsListFilterOption { Value = text });
                            option.Items.Add(i);
                        }
                        return new HiggsListFilter { Label = fl.Label, Options = options };
                    }).Where(fl => fl.Options.Count > 1).ToList();
                }
                result.Lines = rules.Lines.Select(l => new HiggsCardLine(l.Fields, l.Icon)).ToList();
                result.Refreshable = bound != null && rules.Refresh != false;
                if (rules.ViewAllRoute != null && Href(rules.ViewAllRoute, platform) is { } all) { result.LinkHref = all; result.LinkLabel = rules.ViewAllLabel; result.LinkAsButton = rules.ViewAllAsButton; }
            }
            else
            {
                // A record (one loaded object) fills its inputs, so it can be edited; read-only fields show as values.
                result.Cells = fields.Select(f =>
                {
                    if (IsDisplay(f.FieldType, f.IsReadOnly) || (bound != null && f.IsReadOnly))
                        return ValueCell(f, bound?.Node, platform);
                    if (bound?.Node is { } record && Lookup(record, f.EntityFieldName) is { } value)
                        f.Value = InputValue(f.FieldType, value);
                    else if (f.Value?.Contains("{{") == true)
                    {
                        // A default that names a value, e.g. "{{Query.apartmentId}}" for a form opened from a list; empty when there is none.
                        // Kept only when it fits the field (a number for a number, one of the choices for a choice), so a
                        // hand-edited address can't put a value in the form that the user never picked.
                        f.Value = AddressDefault(f.FieldType, f.OptionsJson, RuntimeUrlTemplate.Fill(f.Value, values, escape: false, out _));
                        f.ValueFromAddress = f.Value != null;
                    }
                    return new HiggsDynamicCell { Row = f.Row ?? 0, Width = f.Width ?? 12, Field = f };
                }).ToList();
                // A record drawn as one card (Cards) takes its workflow's row link and row buttons, as a list row does.
                if (result.Template == HiggsSectionTemplate.Cards && bound?.Node is { ValueKind: JsonValueKind.Object } one)
                {
                    var rules = RuntimeListRules.Parse(section.WorkflowJson);
                    var href = rules.RowHref(one, values);
                    result.ItemHrefs.Add(href != null && string.Equals(platform, "Portal", StringComparison.OrdinalIgnoreCase) ? href + (href.Contains('?') ? "&" : "?") + "platform=Portal" : href);
                    result.ItemActions.Add(canEdit ? rules.ActionsFor(one, values) : new());
                    result.UntitledText = rules.UntitledText;
                }
            }
            return result;
        }

        /// <summary>
        /// What an empty list says when the metadata doesn't: the entity's name in words, e.g. "PartnerTask" →
        /// "No partner tasks yet", "Apartments" → "No apartments yet"; "No records yet" without one.
        /// </summary>
        public static string DefaultEmptyText(string? entityName)
        {
            if (string.IsNullOrWhiteSpace(entityName)) return "No records yet";
            var words = System.Text.RegularExpressions.Regex.Replace(entityName.Trim(), "(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ").ToLowerInvariant();
            var plural = words.EndsWith('s') ? words : words.EndsWith('y') && !words.EndsWith("ay") && !words.EndsWith("ey") && !words.EndsWith("oy") ? words[..^1] + "ies" : words + "s";
            return $"No {plural} yet";
        }

        /// <summary>The Higgs template for a section's layoutTemplate number; a Card when it is missing or unknown.</summary>
        public static HiggsSectionTemplate TemplateOf(int? layoutTemplate)
            => layoutTemplate is { } n && Enum.IsDefined((HiggsSectionTemplate)n) ? (HiggsSectionTemplate)n : HiggsSectionTemplate.Card;

        private static HiggsDynamicCell ValueCell(HiggsField f, JsonElement? record, string platform)
        {
            var value = new HiggsDisplayValue { Label = f.DisplayName, FieldType = f.FieldType, Key = string.IsNullOrWhiteSpace(f.EntityFieldName) ? f.FieldName : f.EntityFieldName, RenderConditionExpression = f.RenderConditionExpression };
            if (f.FieldType is HiggsFieldType.Button or HiggsFieldType.Link)
            {
                value.Href = Href(f.Value, platform);
                // A tile's note from the record, e.g. tooltip "{todayProgress.total} today" -> "3 today"; none without data.
                if (record is { } data && !string.IsNullOrWhiteSpace(f.Tooltip) && f.Tooltip.Contains('{')) value.Text = FillNote(f.Tooltip, data);
                // A trend arrow beside the note, e.g. optionsJson {"trend":"fieldPartnerTrend.direction","trendText":"fieldPartnerTrend.change"}.
                // The metadata's own optionsJson: the field's OptionsJson holds only choices, so the trend keys are not there.
                if (record is { } trendData) (value.Trend, value.TrendText) = TileTrend(f.Parameters?.TryGetValue(RuntimeFieldMapper.MetadataOptionsKey, out var raw) == true ? raw as string : null, trendData);
                // The tile icon: the field's placeholder names it (an icon word or class), else it is guessed from the route.
                value.Icon = RuntimeIcons.Resolve(f.Placeholder, f.Value, f.DisplayName);
            }
            else
            {
                var raw = record is { } r ? Lookup(r, f.EntityFieldName) : null;
                value.Raw = raw is { ValueKind: JsonValueKind.String } text ? text.GetString()
                    : raw is { ValueKind: JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False } plain ? plain.GetRawText() : null;
                value.Text = record != null ? RuntimeDisplayFormat.Format(f, raw) : null;
                // A label with its own fixed text (an explanation) keeps it when the loaded record has no value of that name.
                if (record != null && raw is null or { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined } && f.FieldType == HiggsFieldType.Label
                    && !string.IsNullOrWhiteSpace(f.Value) && !f.Value.Contains("{{")) value.Text = f.Value.Trim();
                // A file or image field holds file ids: they go to the picture, and the text says how many.
                if (f.FieldType is HiggsFieldType.FileUpload or HiggsFieldType.ImageUpload or HiggsFieldType.Image && record != null)
                {
                    var ids = (value.Text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(t => t != RuntimeDisplayFormat.Empty).ToList();
                    value.FileIds = ids.Count > 0 ? string.Join(",", ids) : null;
                    var noun = f.FieldType == HiggsFieldType.FileUpload ? "file" : "photo";
                    value.Text = ids.Count == 0 ? RuntimeDisplayFormat.Empty : $"{ids.Count} {noun}{(ids.Count == 1 ? "" : "s")}";
                }
                var isNumber = double.TryParse(value.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var number);
                // Only a count the API sends as a number is drawn big; digits in text (a mobile number, a PIN code) stay text.
                value.IsStat = isNumber && raw is { ValueKind: JsonValueKind.Number } && f.FieldType == HiggsFieldType.Label;
                value.Percent = isNumber && f.FieldType == HiggsFieldType.ProgressBar ? number : 0;
                value.Tone = ToneOf(f, raw);
                // Kept for section types that show it in place of a missing value (a greeting's "there"); other types still show a dash.
                value.Placeholder = string.IsNullOrWhiteSpace(f.Placeholder) ? null : f.Placeholder;
            }
            return new HiggsDynamicCell { Row = f.Row ?? 0, Width = f.Width ?? 12, Value = value };
        }

        /// <summary>
        /// The status colour of a value: the field's option for it (matched by value or text, any case) names it as
        /// "style" or "tone", e.g. [{"Value":"Pending","Style":"warning"}]. Null when the field has no such option.
        /// </summary>
        public static string? ToneOf(HiggsField f, JsonElement? raw)
        {
            if (raw is not { ValueKind: JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False } v) return null;
            if (f.Parameters?.TryGetValue(RuntimeFieldMapper.MetadataOptionsKey, out var o) != true || o is not string json || string.IsNullOrWhiteSpace(json)) return null;
            var text = v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString();
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
                foreach (var option in doc.RootElement.EnumerateArray())
                {
                    if (option.ValueKind != JsonValueKind.Object) continue;
                    var matches = new[] { "value", "text" }.Any(k => Lookup(option, k) is { } m && string.Equals(m.ValueKind == JsonValueKind.String ? m.GetString() : m.ToString(), text, StringComparison.OrdinalIgnoreCase));
                    if (!matches) continue;
                    var tone = Lookup(option, "style") ?? Lookup(option, "tone");
                    return tone is { ValueKind: JsonValueKind.String } t && !string.IsNullOrWhiteSpace(t.GetString()) ? t.GetString()!.Trim() : null;
                }
            }
            catch (JsonException) { }
            return null;
        }

        private static readonly HashSet<string> TrendWays = new(StringComparer.OrdinalIgnoreCase) { "up", "down", "flat" };

        /// <summary>
        /// A tile's trend from its optionsJson: {"trend":"path to up|down|flat","trendText":"path to the change"}. The direction is
        /// null unless the record holds one of the three words; a positive number as the change gets a "+". (null, null) without it.
        /// </summary>
        public static (string? Trend, string? Text) TileTrend(string? optionsJson, JsonElement record)
        {
            if (string.IsNullOrWhiteSpace(optionsJson) || !optionsJson.TrimStart().StartsWith('{')) return (null, null);
            try
            {
                using var doc = JsonDocument.Parse(optionsJson);
                if (Str(doc.RootElement, "trend") is not { } path || Lookup(record, path) is not { ValueKind: JsonValueKind.String } way
                    || way.GetString()?.Trim() is not { } w || !TrendWays.Contains(w)) return (null, null);
                string? text = null;
                if (Str(doc.RootElement, "trendText") is { } textPath && Lookup(record, textPath) is { } t)
                    text = t.ValueKind == JsonValueKind.Number && t.TryGetDecimal(out var n)
                        ? (n > 0 ? "+" : "") + n.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        : t.ValueKind == JsonValueKind.String ? t.GetString() : null;
                return (w.ToLowerInvariant(), string.IsNullOrWhiteSpace(text) ? null : text.Trim());
            }
            catch (JsonException) { return (null, null); }
        }

        /// <summary>A note with {path} parts filled from the record; null when a part has no value.</summary>
        public static string? FillNote(string template, JsonElement record)
        {
            var missing = false;
            var text = System.Text.RegularExpressions.Regex.Replace(template, @"\{([A-Za-z0-9_.]+)\}", m =>
            {
                var v = Lookup(record, m.Groups[1].Value);
                if (v is not { ValueKind: JsonValueKind.String or JsonValueKind.Number } found) { missing = true; return ""; }
                return found.ValueKind == JsonValueKind.String ? found.GetString() ?? "" : found.ToString();
            });
            return missing ? null : text;
        }

        /// <summary>A loaded value as an input holds it: dates as the browser's date inputs expect, lists comma-joined.</summary>
        /// <summary>
        /// A default filled from the address (e.g. "{{Query.apartmentId}}"), or null when it doesn't fit the field: a number
        /// field takes a number, a date field a date, and a choice with its options in metadata one of those options.
        /// (A choice whose options load from an API is checked by the drop-down once they have loaded.)
        /// </summary>
        public static string? AddressDefault(HiggsFieldType type, string? optionsJson, string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            value = value.Trim();
            switch (type)
            {
                case HiggsFieldType.Number or HiggsFieldType.Currency or HiggsFieldType.Percentage or HiggsFieldType.Stepper
                    or HiggsFieldType.Rating or HiggsFieldType.Slider:
                    return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _) ? value : null;
                case HiggsFieldType.Date or HiggsFieldType.DateTime:
                    return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ? value : null;
                case HiggsFieldType.Boolean or HiggsFieldType.ToggleSwitch:
                    return bool.TryParse(value, out _) ? value.ToLowerInvariant() : null;
            }
            if (type is HiggsFieldType.DropDown or HiggsFieldType.RadioButton or HiggsFieldType.CheckBoxSingleSelect or HiggsFieldType.ChipList
                && !string.IsNullOrWhiteSpace(optionsJson))
            {
                try
                {
                    using var doc = JsonDocument.Parse(optionsJson);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() > 0)
                        return doc.RootElement.EnumerateArray().Any(o => o.ValueKind == JsonValueKind.Object
                            && o.TryGetProperty("Value", out var v) && string.Equals(v.ToString(), value, StringComparison.OrdinalIgnoreCase)) ? value : null;
                }
                catch (JsonException) { return null; }
            }
            return value;
        }

        public static string? InputValue(HiggsFieldType type, JsonElement value)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.Null or JsonValueKind.Undefined: return null;
                case JsonValueKind.True: return "true";
                case JsonValueKind.False: return "false";
                case JsonValueKind.Array:
                    return string.Join(",", value.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString()));
                case JsonValueKind.String:
                    var text = value.GetString();
                    if (type is HiggsFieldType.Date or HiggsFieldType.DateTime
                        && DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d))
                        return type == HiggsFieldType.Date ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : d.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
                    return text;
                default:
                    return value.GetRawText();
            }
        }

        /// <summary>Case-insensitive property lookup; dotted paths allowed ("a.b").</summary>
        public static JsonElement? Lookup(JsonElement element, string path)
        {
            JsonElement? current = element;
            foreach (var part in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
            {
                if (current is not { ValueKind: JsonValueKind.Object } o) return null;
                current = null;
                foreach (var p in o.EnumerateObject())
                    if (string.Equals(p.Name, part, StringComparison.OrdinalIgnoreCase)) { current = p.Value; break; }
            }
            return current;
        }

        /// <summary>The section's first GET callApi step on OnLoad, or null.</summary>
        public static RuntimeOnLoadCall? OnLoadCall(string? workflowJson) => OnLoadCalls(workflowJson).FirstOrDefault();

        /// <summary>Every GET callApi step of a section's OnLoad, in order.</summary>
        public static List<RuntimeOnLoadCall> OnLoadCalls(string? workflowJson)
        {
            var calls = new List<RuntimeOnLoadCall>();
            if (string.IsNullOrWhiteSpace(workflowJson)) return calls;
            try
            {
                using var doc = JsonDocument.Parse(workflowJson);
                if (Lookup(doc.RootElement, "events.OnLoad") is not { ValueKind: JsonValueKind.Array } steps) return calls;
                foreach (var written in steps.EnumerateArray())
                {
                    var step = RuntimeWorkflowSteps.Flatten(written);
                    if (Str(step, "action") != "callApi" || Str(step, "url") is not { } url) continue;
                    if (!string.Equals(Str(step, "httpMethod") ?? Str(step, "method") ?? "GET", "GET", StringComparison.OrdinalIgnoreCase)) continue;
                    calls.Add(new RuntimeOnLoadCall(url, Str(step, "resultPath"), Str(step, "bindAs")));
                }
            }
            catch (JsonException) { }
            return calls;
        }

        /// <summary>
        /// One section's data from several steps' results: lists are joined in step order; objects are merged, a
        /// later step's value winning. Null when there is none.
        /// </summary>
        public static JsonElement? Combine(IReadOnlyList<JsonElement> parts, bool isList)
        {
            if (parts.Count == 0) return null;
            if (parts.Count == 1) return parts[0];
            using var stream = new MemoryStream();
            using (var w = new Utf8JsonWriter(stream))
            {
                if (isList)
                {
                    w.WriteStartArray();
                    foreach (var item in parts.SelectMany(p => p.EnumerateArray())) item.WriteTo(w);
                    w.WriteEndArray();
                }
                else
                {
                    var merged = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
                    var order = new List<string>();
                    foreach (var prop in parts.SelectMany(p => p.EnumerateObject()))
                    {
                        if (!merged.ContainsKey(prop.Name)) order.Add(prop.Name);
                        merged[prop.Name] = prop.Value;
                    }
                    w.WriteStartObject();
                    foreach (var name in order) { w.WritePropertyName(name); merged[name].WriteTo(w); }
                    w.WriteEndObject();
                }
            }
            return JsonDocument.Parse(stream.ToArray()).RootElement.Clone();
        }

        private static string? Str(JsonElement e, string name) => Lookup(e, name) is { ValueKind: JsonValueKind.String } v ? v.GetString() : null;

        /// <summary>Names of the required fields still empty (hidden fields don't count). A switch always has a value, so it never counts.</summary>
        public static List<string> MissingRequired(HiggsDynamicPageModel model)
            => model.ShownEditableFields
                .Where(f => f.IsRequired && f.FieldType is not (HiggsFieldType.ToggleSwitch or HiggsFieldType.Boolean) && string.IsNullOrWhiteSpace(f.Value))
                .Select(f => f.DisplayName).ToList();
    }
}
