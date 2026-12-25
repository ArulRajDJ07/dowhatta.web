using System.Globalization;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Field render conditions (renderConditionExpression), checked by the rule checker (7.3) against the page as it
    /// stands: Fields (every input's current value by entityFieldName, hidden ones too, and the read-only values loaded with the page), Route and Query (the address),
    /// User (id) and Session (the flow's values from earlier steps, e.g. {{Session.VehicleType}} == 'Bike'). A field with no condition always shows; one whose condition can't be read shows too, so a
    /// mistake in metadata never hides an input.
    /// </summary>
    public static class RuntimeConditions
    {
        public static Func<HiggsField, bool>? For(HiggsDynamicPageModel model, RuntimeTemplateValues values)
        {
            var fields = model.Sections.SelectMany(s => s.Cells).Select(c => c.Field).OfType<HiggsField>().ToList();
            if (!fields.Any(f => !string.IsNullOrWhiteSpace(f.RenderConditionExpression))) return null;
            var shows = Evaluator(model, values, fields);
            return field => shows(field.RenderConditionExpression);
        }

        /// <summary>
        /// A label or link (a read-only value, not an input) with a render condition is left out of the page while the
        /// condition is false, e.g. a notice that only shows when the API sent one: "Fields.ProfileNotice". Decided once, when the
        /// page is built, from the values loaded with it. A condition that can't be read keeps the value.
        /// </summary>
        public static void DropHiddenDisplayValues(HiggsDynamicPageModel model, RuntimeTemplateValues values)
        {
            var conditional = model.Sections.SelectMany(s => s.Cells).Select(c => c.Value).OfType<HiggsDisplayValue>()
                .Any(v => !string.IsNullOrWhiteSpace(v.RenderConditionExpression));
            if (!conditional) return;
            var shows = Evaluator(model, values, model.Sections.SelectMany(s => s.Cells).Select(c => c.Field).OfType<HiggsField>().ToList());
            foreach (var section in model.Sections)
                section.Cells.RemoveAll(c => c.Value is { } v && !shows(v.RenderConditionExpression));
        }

        private static Func<string?, bool> Evaluator(HiggsDynamicPageModel model, RuntimeTemplateValues values, List<HiggsField> fields)
        {
            // Read-only values loaded with the page (e.g. a record's "Access") count as Fields too; an input of the same name wins.
            var loaded = model.Sections.SelectMany(s => s.Cells).Select(c => c.Value).OfType<HiggsDisplayValue>()
                .Where(v => !string.IsNullOrWhiteSpace(v.Key) && v.Raw != null).ToList();

            var query = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in values.Query) query[kv.Key] = kv.Value;
            var route = new Dictionary<string, object?>(query, StringComparer.OrdinalIgnoreCase);
            foreach (var kv in values.Route) route[kv.Key] = kv.Value;
            var user = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["id"] = values.UserId };
            var session = values.Session.ToDictionary(kv => kv.Key, kv => (object?)kv.Value, StringComparer.OrdinalIgnoreCase);

            return expression =>
            {
                if (string.IsNullOrWhiteSpace(expression)) return true;
                var scopes = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Fields"] = Current(fields, loaded),
                    ["Route"] = route,
                    ["Query"] = query,
                    ["User"] = user,
                    ["Session"] = session,
                };
                return !RuleEvaluator.TryEvaluate(expression, scopes, out var shown, out _) || shown;
            };
        }

        // Every field's value as the rule checker compares it: typed where it reads as its type, else the text.
        private static Dictionary<string, object?> Current(IEnumerable<HiggsField> fields, IEnumerable<HiggsDisplayValue> shown)
        {
            var current = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var v in shown) current[v.Key!] = v.Raw;
            foreach (var f in fields)
            {
                var key = string.IsNullOrWhiteSpace(f.EntityFieldName) ? f.FieldName : f.EntityFieldName;
                if (string.IsNullOrWhiteSpace(key)) continue;
                current[key] = RuntimeFormValues.TryConvert(f.FieldType, f.Value, out var typed) ? Plain(typed) : f.Value;
            }
            return current;
        }

        // Dates and times become ISO text so they compare in order; lists become their joined text.
        private static object? Plain(object? v) => v switch
        {
            DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime t => t.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            TimeOnly t => t.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            string[] a => string.Join(",", a),
            _ => v,
        };
    }
}
