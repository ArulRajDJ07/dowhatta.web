using Microsoft.Extensions.Configuration;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Hand-built pages a product has replaced with metadata pages (/app/{route}), switched per product in configuration:
    /// <code>
    /// "DoWhattaRuntime": { "RetiredPages": { "KonnectIN": {
    ///     "Enabled": true,
    ///     "Map": { "/home": "", "/my-tasks": "tasks" } } } }
    /// </code>
    /// With Enabled, opening a mapped path goes to /app/{route} instead ("" = the user's landing page). A key ending in
    /// "/*" ("/studio/*") also covers every address under it; an exact key wins over one of those.
    /// Turning Enabled off brings the old pages back; nothing is deleted.
    /// </summary>
    public sealed class RetiredPages
    {
        public const string Section = "DoWhattaRuntime:RetiredPages";

        private readonly IConfiguration _configuration;

        public RetiredPages(IConfiguration configuration) => _configuration = configuration;

        /// <summary>The /app address that replaces <paramref name="path"/> for <paramref name="product"/>, or null to stay.</summary>
        public string? RedirectFor(string product, string? path)
        {
            var section = _configuration.GetSection($"{Section}:{product}");
            if (!bool.TryParse(section["Enabled"], out var on) || !on) return null;

            var current = Clean(path);
            if (current == null) return null;
            var entries = section.GetSection("Map").GetChildren().ToList();
            var match = entries.FirstOrDefault(e => string.Equals(Clean(e.Key), current, StringComparison.OrdinalIgnoreCase))
                        ?? entries.FirstOrDefault(e => Covers(e.Key, current));
            if (match == null) return null;
            var route = RuntimeRoutes.Normalize(match.Value);
            return route == null ? "/app" : "/app/" + route;
        }

        // "/studio/*" covers "studio" and "studio/feature".
        private static bool Covers(string key, string current)
        {
            var k = Clean(key);
            if (k == null || !k.EndsWith("/*", StringComparison.Ordinal)) return false;
            var prefix = k[..^2];
            return string.Equals(current, prefix, StringComparison.OrdinalIgnoreCase)
                   || current.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);
        }

        // "/Home/?x=1" and "home" are the same page; "/" is never retired (it is the sign-in page).
        private static string? Clean(string? path)
        {
            var p = (path ?? "").Split('?', '#')[0].Trim().Trim('/');
            return p.Length == 0 ? null : p;
        }
    }
}
