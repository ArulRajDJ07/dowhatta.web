using Microsoft.AspNetCore.Mvc;
using DoWhatta.Web.Platform.Service.Settings;

namespace DoWhatta.Web.Studio.Controllers;

[ApiController]
public class ManifestController : ControllerBase
{
    private readonly ProductSettings _productSettings;

    public ManifestController(ProductSettings productSettings)
    {
        _productSettings = productSettings;
    }

    [HttpGet]
    [Route("/manifest.json")]
    [Produces("application/json")]
    public IActionResult GetManifest()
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

        return Ok(manifest);
    }

    [HttpGet]
    [Route("/api/pwa/config")]
    [Produces("application/json")]
    public IActionResult GetPwaConfig()
    {
        // Debug endpoint to verify configuration
        return Ok(new
        {
            productVariant = _productSettings.ProductVariant,
            title = _productSettings.Title,
            description = _productSettings.Description,
            manifestUrl = "/manifest.json",
            message = "This is what the PWA will use"
        });
    }
}
