using DoWhatta.Web.Platform.Service.Settings;
using DoWhatta.Web.Studio.Modules;
using System.Text.Json;

namespace DoWhatta.Web.Studio.Middleware;

/// <summary>
/// Serves /manifest.json for the running product (name, colours and icon from its ProductModule).
/// </summary>
public class DynamicManifestMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly RequestDelegate _next;
    private readonly ProductSettings _productSettings;
    private readonly ProductModule _productModule;

    public DynamicManifestMiddleware(RequestDelegate next, ProductSettings productSettings, ProductModule productModule)
    {
        _next = next;
        _productSettings = productSettings;
        _productModule = productModule;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.Equals("/manifest.json", StringComparison.OrdinalIgnoreCase))
        {
            var manifest = ProductManifest.Build(_productModule, _productSettings);

            context.Response.ContentType = "application/manifest+json";
            context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
            context.Response.Headers.Pragma = "no-cache";
            context.Response.Headers.Expires = "0";

            await context.Response.WriteAsync(JsonSerializer.Serialize(manifest, JsonOptions));
            return;
        }

        await _next(context);
    }
}
