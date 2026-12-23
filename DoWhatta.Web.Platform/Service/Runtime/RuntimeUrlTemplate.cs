using System.Globalization;
using System.Text.RegularExpressions;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>What an OnLoad URL may name: {{Today}}, {{Now}}, {{User.id}}, {{Query.x}} and {{Route.x}}.</summary>
    public sealed record RuntimeTemplateValues(DateTimeOffset Now, string? UserId, IReadOnlyDictionary<string, string> Query)
    {
        /// <summary>The page's route values ("tasks/{id}" opened as "tasks/7": id = 7): {{Route.x}}, then the query.</summary>
        public IReadOnlyDictionary<string, string> Route { get; init; } = new Dictionary<string, string>();

        /// <summary>The platform the page was opened on ("Mobile", "Portal"): reloadRuntimeContext loads it again.</summary>
        public string? Platform { get; init; }

        /// <summary>The user's landing route ({{Runtime.landingRoute}}), for routing after a save.</summary>
        public string? LandingRoute { get; init; }

        /// <summary>The list row a row link or row action is for: {{Row.x}}.</summary>
        public System.Text.Json.JsonElement? Row { get; init; }

        /// <summary>The flow's values when the page opened ({{Session.x}}), e.g. a choice made on an earlier step.</summary>
        public IReadOnlyDictionary<string, string?> Session { get; init; } = new Dictionary<string, string?>();

        /// <summary>The values for an address such as "/app/tasks/7?tab=notes": the query here, route values via <see cref="Route"/>.</summary>
        public static RuntimeTemplateValues For(string? currentPath, string? userId, DateTimeOffset now)
        {
            var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var q = currentPath?.IndexOf('?') is int i and >= 0 ? currentPath[(i + 1)..].Split('#')[0] : "";
            foreach (var pair in q.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = pair.Split('=', 2);
                var key = Uri.UnescapeDataString(parts[0].Replace('+', ' '));
                if (key.Length > 0) query.TryAdd(key, parts.Length > 1 ? Uri.UnescapeDataString(parts[1].Replace('+', ' ')) : "");
            }
            return new RuntimeTemplateValues(now, userId, query);
        }
    }

    public static class RuntimeUrlTemplate
    {
        private static readonly Regex Token = new(@"\{\{\s*([A-Za-z]+)(?:\.([A-Za-z0-9_\-]+))?\s*\}\}", RegexOptions.Compiled);

        /// <summary>
        /// The URL with every {{…}} filled in (URL-escaped); null when one has no value, with its name in
        /// <paramref name="missing"/>. {{Today}} is the date in the display time zone, {{Now}} the UTC moment.
        /// </summary>
        public static string? Resolve(string url, RuntimeTemplateValues values, out string? missing)
            => Fill(url, values, escape: true, out missing);

        /// <summary>The text with every {{…}} filled in as is (not escaped); null when one has no value.</summary>
        public static string? Fill(string text, RuntimeTemplateValues values, bool escape, out string? missing)
        {
            string? gap = null;
            var result = Token.Replace(text, m =>
            {
                var value = ValueOf(m.Groups[1].Value, m.Groups[2].Success ? m.Groups[2].Value : null, values);
                if (value == null) { gap ??= m.Value.Trim('{', '}', ' '); return m.Value; }
                return escape ? Uri.EscapeDataString(value) : value;
            });
            missing = gap;
            return gap == null ? result : null;
        }

        /// <summary>A JSON body with {{…}} filled in inside its strings; a string that is only "{{Row.x}}" keeps the row value's type.</summary>
        public static string FillJson(System.Text.Json.JsonElement body, RuntimeTemplateValues values, out string? missing)
        {
            string? gap = null;
            using var stream = new MemoryStream();
            using (var w = new System.Text.Json.Utf8JsonWriter(stream)) Write(body, w, values, ref gap);
            missing = gap;
            return System.Text.Encoding.UTF8.GetString(stream.ToArray());
        }

        private static void Write(System.Text.Json.JsonElement e, System.Text.Json.Utf8JsonWriter w, RuntimeTemplateValues values, ref string? gap)
        {
            switch (e.ValueKind)
            {
                case System.Text.Json.JsonValueKind.Object:
                    w.WriteStartObject();
                    foreach (var p in e.EnumerateObject()) { w.WritePropertyName(p.Name); Write(p.Value, w, values, ref gap); }
                    w.WriteEndObject();
                    break;
                case System.Text.Json.JsonValueKind.Array:
                    w.WriteStartArray();
                    foreach (var item in e.EnumerateArray()) Write(item, w, values, ref gap);
                    w.WriteEndArray();
                    break;
                case System.Text.Json.JsonValueKind.String:
                    var s = e.GetString()!;
                    var whole = Token.Match(s);
                    if (whole.Success && whole.Length == s.Length && whole.Groups[1].Value.Equals("row", StringComparison.OrdinalIgnoreCase)
                        && values.Row is { } row && RuntimePageBuilder.Lookup(row, whole.Groups[2].Value) is { ValueKind: not System.Text.Json.JsonValueKind.Null } raw)
                    {
                        raw.WriteTo(w);
                        break;
                    }
                    var filled = Fill(s, values, escape: false, out var m);
                    gap ??= m;
                    w.WriteStringValue(filled ?? s);
                    break;
                default:
                    e.WriteTo(w);
                    break;
            }
        }

        private static string? ValueOf(string name, string? key, RuntimeTemplateValues v) => name.ToLowerInvariant() switch
        {
            "today" when key == null => TimeZoneInfo.ConvertTime(v.Now, RuntimeDisplayFormat.Zone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            "now" when key == null => v.Now.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            "user" when string.Equals(key, "id", StringComparison.OrdinalIgnoreCase) => string.IsNullOrWhiteSpace(v.UserId) ? null : v.UserId,
            "route" when key != null && v.Route.TryGetValue(key, out var r) && r.Length > 0 => r,
            "query" or "route" when key != null => v.Query.TryGetValue(key, out var q) && q.Length > 0 ? q : null,
            "row" when key != null && v.Row is { } row => RuntimeListRules.Text(RuntimePageBuilder.Lookup(row, key)) is { Length: > 0 } r ? r : null,
            _ => null,
        };
    }
}
