using DoWhatta.Web.Platform.Service.Settings;
using System.Text.Json;

namespace DoWhatta.Web.Studio.Middleware;

public class DynamicManifestMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ProductSettings _productSettings;

    public DynamicManifestMiddleware(RequestDelegate next, ProductSettings productSettings)
    {
        _next = next;
        _productSettings = productSettings;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Intercept manifest.json requests
        if (context.Request.Path.Equals("/manifest.json", StringComparison.OrdinalIgnoreCase))
        {
            var productName = _productSettings.ProductVariant switch
            {
                "Joshbrains" => "JoshBrains",
                "Storewings" => "StoreWings",
                "KonnetIn" => "KonnetIN",
                "Studio" => "DoWhatta Studio",
                "StudioMobile" => "DoWhatta Studio Mobile",
                _ => "AppStars Platform"
            };

            var shortName = _productSettings.ProductVariant switch
            {
                "Joshbrains" => "JoshBrains",
                "Storewings" => "StoreWings",
                "KonnetIn" => "KonnetIN",
                "Studio" => "Studio",
                "StudioMobile" => "Studio",
                _ => "AppStars"
            };

            var description = !string.IsNullOrEmpty(_productSettings.Description)
                ? _productSettings.Description
                : $"{productName} - AppStars Platform";

            var manifest = new
            {
                name = productName,
                short_name = shortName,
                description = description,
                start_url = "/",
                scope = "/",
                display = "standalone",
                background_color = "#ffffff",
                theme_color = "#667eea",
                orientation = "any",
                icons = new[]
                {
                    new
                    {
                        src = "_content/Higgs.Blazor.Theme/img/theappstars-favicon.png",
                        type = "image/png",
                        sizes = "192x192"
                    },
                    new
                    {
                        src = "_content/Higgs.Blazor.Theme/img/theappstars-favicon.png",
                        type = "image/png",
                        sizes = "512x512"
                    }
                },
                categories = new[] { "productivity", "business" },
                screenshots = Array.Empty<object>(),
                shortcuts = new[]
                {
                    new
                    {
                        name = "Home",
                        url = "/",
                        description = "Go to home page"
                    }
                },
                prefer_related_applications = false
            };

            context.Response.ContentType = "application/json";
            context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
            context.Response.Headers.Pragma = "no-cache";
            context.Response.Headers.Expires = "0";
            
            await context.Response.WriteAsync(JsonSerializer.Serialize(manifest, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            }));
            
            return;
        }

        await _next(context);
    }
}
