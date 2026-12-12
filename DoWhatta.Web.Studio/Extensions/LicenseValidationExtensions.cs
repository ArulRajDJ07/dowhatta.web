using DoWhatta.Web.Platform.Service.Extension;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace DoWhatta.Web.Studio.Extensions;

/// <summary>
/// License validation for WebApplication start-up.
/// Wraps the platform-level IServiceProvider extension.
/// </summary>
public static class LicenseValidationExtensions
{
    /// <summary>
    /// Validates the configured license key before the app starts serving requests.
    /// </summary>
    /// <exception cref="InvalidOperationException">The license key was rejected or could not be checked.</exception>
    public static async Task ValidateLicenseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.ValidateLicenseAsync(app.Lifetime.ApplicationStopping);
    }
}
