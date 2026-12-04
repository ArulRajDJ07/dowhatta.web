using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.Web.Platform.Service.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DoWhatta.Web.Platform.Service.Extension;

/// <summary>
/// License validation extensions for IServiceProvider.
/// Can be used from any application type (Web, Console, Worker, etc.)
/// </summary>
public static class LicenseValidationExtensions
{
    /// <summary>
    /// Validates the license and reads application configuration using the provided service provider.
    /// Ensures OrganizationId and ProductId have a valid license.
    /// </summary>
    /// <param name="serviceProvider">The service provider</param>
    /// <returns>A task representing the asynchronous operation</returns>
    /// <exception cref="InvalidOperationException">Thrown when license validation fails</exception>
    public static async Task ValidateLicenseAsync(this IServiceProvider serviceProvider)
    {
        var logger = serviceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("LicenseValidation");

        try
        {
            logger.LogInformation("Starting License Validation...");

            // Get ProductSettings
            var settings = serviceProvider.GetRequiredService<ProductSettings>();

            if (settings.OrganizationId == 0 || settings.ProductId == 0)
            {
                logger.LogWarning("OrganizationId or ProductId not configured. Skipping license validation.");
                return;
            }

            // Check License using IEntitlementService
            var entitlementService = serviceProvider.GetRequiredService<IEntitlementService>();

            var licenseResult = await entitlementService.CheckLicenseAsync(
                settings.OrganizationId,
                settings.ProductId);

            if (!licenseResult.IsValid)
            {
                logger.LogError("License validation failed: {ErrorMessage}", licenseResult.ErrorMessage);
                throw new InvalidOperationException(
                    $"License validation failed for OrganizationId: {settings.OrganizationId}, " +
                    $"ProductId: {settings.ProductId}. Error: {licenseResult.ErrorMessage}");
            }

            logger.LogInformation(
                "License validation successful - Application: {ApplicationName}, License: {LicenseKey}, Expires: {ExpiryDate}, Status: {Status}",
                licenseResult.ApplicationName,
                licenseResult.LicenseKey,
                licenseResult.LicenseExpiryDate,
                licenseResult.ProductStatus);

            // Optionally, fetch and log additional product information
            await LogProductDetailsAsync(entitlementService, settings, logger);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error during license validation");
            throw new InvalidOperationException("License validation failed due to an unexpected error. See logs for details.", ex);
        }
    }

    private static async Task LogProductDetailsAsync(
        IEntitlementService entitlementService,
        ProductSettings settings,
        ILogger logger)
    {
        try
        {
            var productInfo = await entitlementService.GetProductByIdAsync(
                settings.OrganizationId,
                settings.ProductId);

            if (productInfo != null)
            {
                logger.LogInformation(
                    "Product Info - Name: {Name}, Code: {Code}, Version: {Version}, Type: {Type}",
                    productInfo.Name,
                    productInfo.Code,
                    productInfo.Version,
                    productInfo.ProductType);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to retrieve detailed product information");
        }
    }
}
