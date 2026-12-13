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
    /// With Enabled, opening a mapped path goes to /app/{route} instead ("" = the user's landing page).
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
            foreach (var entry in section.GetSection("Map").GetChildren())
            {
                if (!string.Equals(Clean(entry.Key), current, StringComparison.OrdinalIgnoreCase)) continue;
                var route = RuntimeRoutes.Normalize(entry.Value);
                return route == null ? "/app" : "/app/" + route;
            }
            return null;
        }

        // "/Home/?x=1" and "home" are the same page; "/" is never retired (it is the sign-in page).
        private static string? Clean(string? path)
        {
            var p = (path ?? "").Split('?', '#')[0].Trim().Trim('/');
            return p.Length == 0 ? null : p;
        }
    }
}
