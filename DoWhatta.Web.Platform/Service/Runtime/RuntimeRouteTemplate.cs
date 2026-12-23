using System.Text.RegularExpressions;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// A page route that may hold parameters as whole segments, e.g. "tasks/{id}" (the same rules as the API's
    /// RouteTemplate). "tasks/7" matches it with id = "7". A route without braces only matches itself.
    /// </summary>
    public sealed class RuntimeRouteTemplate
    {
        private static readonly Regex Param = new(@"^\{([A-Za-z_][A-Za-z0-9_]*)\}$", RegexOptions.Compiled);
        private readonly string[] _segments;

        private RuntimeRouteTemplate(string route, string[] segments, List<string> parameters)
        {
            Route = route;
            _segments = segments;
            Parameters = parameters;
        }

        public string Route { get; }

        /// <summary>Parameter names in order; empty for a plain route.</summary>
        public IReadOnlyList<string> Parameters { get; }

        /// <summary>How many segments are fixed text: with two templates matching, the one with more wins.</summary>
        public int LiteralCount => _segments.Length - Parameters.Count;

        /// <summary>Null when a segment mixes text and braces ("task-{id}") or a name is bad or used twice.</summary>
        public static RuntimeRouteTemplate? TryParse(string? route)
        {
            var segments = (route ?? "").Trim().Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            var names = new List<string>();
            foreach (var s in segments)
            {
                if (!s.Contains('{') && !s.Contains('}')) continue;
                var m = Param.Match(s);
                if (!m.Success || names.Contains(m.Groups[1].Value, StringComparer.OrdinalIgnoreCase)) return null;
                names.Add(m.Groups[1].Value);
            }
            return segments.Length == 0 ? null : new RuntimeRouteTemplate(string.Join('/', segments), segments, names);
        }

        /// <summary>Matches an address route ("tasks/7"); the values are URL-decoded. A route still holding braces never matches.</summary>
        public bool TryMatch(string? route, out Dictionary<string, string> values)
        {
            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (route == null || route.Contains('{') || route.Contains('}')) return false;
            var parts = route.Trim().Trim('/').Split('?', 2)[0].Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != _segments.Length) return false;
            var p = 0;
            for (var i = 0; i < parts.Length; i++)
            {
                if (_segments[i].StartsWith('{'))
                {
                    var value = Uri.UnescapeDataString(parts[i]);
                    if (value.Length == 0) return false;
                    values[Parameters[p++]] = value;
                }
                else if (!string.Equals(_segments[i], parts[i], StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }
    }
}
