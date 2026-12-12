using DoWhatta.Web.Platform.Service.Settings;

namespace DoWhatta.Web.Studio.Modules;

/// <summary>
/// Builds the PWA manifest (/manifest.json) from the running product module, so an installed app carries the
/// product's own name, colours and icon. Used by both DynamicManifestMiddleware and ManifestController.
/// </summary>
public static class ProductManifest
{
    public static object Build(ProductModule module, ProductSettings settings)
    {
        var description = !string.IsNullOrEmpty(settings.Description)
            ? settings.Description
            : $"{module.DisplayName} - AppStars Platform";

        return new
        {
            name = module.DisplayName,
            short_name = module.ShortName,
            description,
            start_url = "/",
            scope = "/",
            display = "standalone",
            background_color = module.BackgroundColor,
            theme_color = module.ThemeColor,
            orientation = "any",
            icons = module.IconSizes
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(size => new { src = module.IconPath, type = module.IconType, sizes = size, purpose = "any" })
                .ToArray(),
            categories = new[] { "productivity", "business" },
            screenshots = Array.Empty<object>(),
            shortcuts = new[] { new { name = "Home", url = "/", description = "Go to home page" } },
            prefer_related_applications = false
        };
    }
}
