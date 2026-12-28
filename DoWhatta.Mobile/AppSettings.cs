using System.Reflection;

namespace DoWhatta.Mobile;

/// <summary>
/// Which site the app shows. Values come from the project file (DoWhattaStartUrl, ApplicationTitle),
/// so the same app can serve Konnet, Studio or another product by building with different properties.
/// </summary>
public static class AppSettings
{
    private static string Metadata(string key, string fallback) =>
        typeof(AppSettings).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == key)?.Value is { Length: > 0 } v ? v : fallback;

    public static string StartUrl { get; } = Metadata("DoWhattaStartUrl", "https://konnet.azurewebsites.net/");

    public static string AppName { get; } = Metadata("DoWhattaAppName", "Konnet");

    public static Color BrandColor { get; } = Color.TryParse(Metadata("DoWhattaBrandColor", "#FFFFFF"), out var c) ? c : Colors.White;

    public static string Host => new Uri(StartUrl).Host;

    /// <summary>True when the address belongs to the app's own site and should stay inside the web view.</summary>
    public static bool IsInternal(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && string.Equals(uri.Host, Host, StringComparison.OrdinalIgnoreCase);
}
