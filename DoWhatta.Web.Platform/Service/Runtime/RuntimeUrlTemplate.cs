using System.Globalization;
using System.Text.RegularExpressions;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>What an OnLoad URL may name: {{Today}}, {{Now}}, {{User.id}}, {{Query.x}} and {{Route.x}}.</summary>
    public sealed record RuntimeTemplateValues(DateTimeOffset Now, string? UserId, IReadOnlyDictionary<string, string> Query)
    {
        /// <summary>The values for an address such as "/app/tasks/edit?id=7" (route parameters arrive as query values until 6.4).</summary>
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
        {
            string? gap = null;
            var result = Token.Replace(url, m =>
            {
                var value = ValueOf(m.Groups[1].Value, m.Groups[2].Success ? m.Groups[2].Value : null, values);
                if (value == null) { gap ??= m.Value.Trim('{', '}', ' '); return m.Value; }
                return Uri.EscapeDataString(value);
            });
            missing = gap;
            return gap == null ? result : null;
        }

        private static string? ValueOf(string name, string? key, RuntimeTemplateValues v) => name.ToLowerInvariant() switch
        {
            "today" when key == null => TimeZoneInfo.ConvertTime(v.Now, RuntimeDisplayFormat.Zone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            "now" when key == null => v.Now.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            "user" when string.Equals(key, "id", StringComparison.OrdinalIgnoreCase) => string.IsNullOrWhiteSpace(v.UserId) ? null : v.UserId,
            "query" or "route" when key != null => v.Query.TryGetValue(key, out var q) && q.Length > 0 ? q : null,
            _ => null,
        };
    }
}
