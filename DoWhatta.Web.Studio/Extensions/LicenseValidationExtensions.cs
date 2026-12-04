using DoWhatta.Web.Platform.Service.Extension;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace DoWhatta.Web.Studio.Extensions;

/// <summary>
/// License validation extensions for WebApplication startup.
/// Wraps the platform-level IServiceProvider extension for ASP.NET Core Web applications.
/// </summary>
public static class LicenseValidationExtensions
{
    /// <summary>
    /// Validates the license and reads application configuration at application startup.
    /// Ensures OrganizationId and ProductId have a valid license before the application runs.
    /// </summary>
    /// <param name="app">The WebApplication instance</param>
    /// <returns>A task representing the asynchronous operation</returns>
    /// <exception cref="InvalidOperationException">Thrown when license validation fails</exception>
    public static async Task ValidateLicenseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        // Call the platform-level extension method
        await scope.ServiceProvider.ValidateLicenseAsync();
    }
}
