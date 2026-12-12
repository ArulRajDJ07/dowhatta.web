using System.Net;
using DoWhatta.Web.Platform.Service.Models;
using DoWhatta.Web.Platform.Service.Settings;

namespace DoWhatta.Web.Studio.Middleware;

/// <summary>
/// While the license is blocked (key rejected, or never confirmed because the Platform API can't be reached),
/// every request gets a self-contained "License problem" page with HTTP 503 instead of the app.
/// The page needs no static files, scripts or Blazor circuit, so it works even when the app can't start normally.
/// It refreshes itself every minute, so it clears on its own once the background re-check succeeds.
/// </summary>
public class LicenseGateMiddleware(RequestDelegate next, LicenseContext licenseContext, ProductSettings productSettings)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!licenseContext.IsBlocked)
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers.RetryAfter = "60";

        // Non-page requests (scripts, styles, API calls, the Blazor hub) just get the status code.
        var accept = context.Request.Headers.Accept.ToString();
        if (!HttpMethods.IsGet(context.Request.Method) || !accept.Contains("text/html", StringComparison.OrdinalIgnoreCase))
            return;

        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(BuildPage(), context.RequestAborted);
    }

    private string BuildPage()
    {
        var product = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(productSettings.Title) ? "This app" : productSettings.Title);
        var reason = licenseContext.Status == LicenseStatus.Unreachable
            ? "We couldn't confirm the license because the licensing service can't be reached right now. This page will clear on its own once it's back."
            : "The license key for this app was not accepted, so the app can't open.";
        var detail = WebUtility.HtmlEncode(licenseContext.Message);
        var checkedAt = licenseContext.LastCheckedUtc is { } t ? t.ToString("u") : "not yet";

        return $$"""
            <!DOCTYPE html>
            <html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
            <meta http-equiv="refresh" content="60"><title>License problem</title>
            <style>
              body{margin:0;font-family:"Segoe UI",Roboto,Arial,sans-serif;background:#f4f6f8;color:#1f2328;display:flex;min-height:100vh;align-items:center;justify-content:center}
              .card{background:#fff;max-width:520px;margin:24px;padding:32px;border-radius:12px;box-shadow:0 2px 12px rgba(0,0,0,.08)}
              h1{font-size:22px;margin:0 0 12px} p{line-height:1.5;margin:0 0 12px} .muted{color:#57606a;font-size:13px}
              code{background:#f6f8fa;padding:2px 6px;border-radius:4px;font-size:12px;word-break:break-word}
            </style></head>
            <body><div class="card">
              <h1>License problem</h1>
              <p>{{reason}}</p>
              <p>Please contact your administrator. They can check the license key setting (<code>LicenseManagement:LicenseKey</code>) for {{product}}.</p>
              <p class="muted">Details: {{detail}}</p>
              <p class="muted">Last checked: {{checkedAt}} (UTC)</p>
            </div></body></html>
            """;
    }
}
