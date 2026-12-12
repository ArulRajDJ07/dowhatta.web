using DoWhatta.Web.Platform.Service.Extension;
using DoWhatta.Web.Platform.Service.Models;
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
    /// Checks the configured license key before the app starts serving requests. It never throws:
    /// a blocked license is shown by <see cref="Middleware.LicenseGateMiddleware"/> as a license problem page,
    /// and <see cref="Services.LicenseRecheckService"/> keeps checking in the background.
    /// </summary>
    public static async Task<LicenseStatus> ValidateLicenseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        return await scope.ServiceProvider.ValidateLicenseAsync(app.Lifetime.ApplicationStopping);
    }
}
