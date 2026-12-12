using Microsoft.AspNetCore.Mvc;
using DoWhatta.Web.Platform.Service.Settings;
using DoWhatta.Web.Studio.Modules;

namespace DoWhatta.Web.Studio.Controllers;

[ApiController]
public class ManifestController : ControllerBase
{
    private readonly ProductSettings _productSettings;
    private readonly ProductModule _productModule;

    public ManifestController(ProductSettings productSettings, ProductModule productModule)
    {
        _productSettings = productSettings;
        _productModule = productModule;
    }

    // DynamicManifestMiddleware answers /manifest.json first; this endpoint returns the same manifest.
    [HttpGet]
    [Route("/manifest.json")]
    [Produces("application/json")]
    public IActionResult GetManifest() => Ok(ProductManifest.Build(_productModule, _productSettings));

    [HttpGet]
    [Route("/api/pwa/config")]
    [Produces("application/json")]
    public IActionResult GetPwaConfig()
    {
        // Debug endpoint to verify configuration
        return Ok(new
        {
            productVariant = _productSettings.ProductVariant,
            productModule = string.IsNullOrEmpty(_productModule.Code) ? "(default)" : _productModule.Code,
            title = _productSettings.Title,
            description = _productSettings.Description,
            themeColor = _productModule.ThemeColor,
            icon = _productModule.IconPath,
            manifestUrl = "/manifest.json",
            message = "This is what the PWA will use"
        });
    }
}
