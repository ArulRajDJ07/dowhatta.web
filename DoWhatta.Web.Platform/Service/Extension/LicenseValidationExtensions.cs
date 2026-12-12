using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.Web.Platform.Service.Models;
using DoWhatta.Web.Platform.Service.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DoWhatta.Web.Platform.Service.Extension;

/// <summary>
/// License start-up check. Works from any host type (Web, Console, Worker, MAUI).
/// </summary>
public static class LicenseValidationExtensions
{
    /// <summary>
    /// Registers LicenseSettings, LicenseContext and the anonymous license client.
    /// </summary>
    public static IServiceCollection AddLicenseValidation(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(LicenseSettings.SectionName).Get<LicenseSettings>() ?? new LicenseSettings();
        services.AddSingleton(settings);
        services.AddSingleton<LicenseContext>();
        services.AddHttpClient<ILicenseClient, LicenseClient>(client => client.Timeout = TimeSpan.FromSeconds(30));
        return services;
    }

    /// <summary>
    /// Validates the configured license key against the Platform API. On success the organization and product
    /// from the key replace the ids in ProductSettings and are kept in LicenseContext.
    /// No key configured: logs a warning and keeps the ProductSettings ids (development fallback).
    /// Key configured but invalid, or the API can't be reached: throws, so the app doesn't start unlicensed.
    /// </summary>
    /// <exception cref="InvalidOperationException">The license key was rejected or could not be checked.</exception>
    public static async Task ValidateLicenseAsync(this IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("LicenseValidation");
        var licenseSettings = serviceProvider.GetRequiredService<LicenseSettings>();
        var productSettings = serviceProvider.GetRequiredService<ProductSettings>();
        var licenseContext = serviceProvider.GetRequiredService<LicenseContext>();

        if (!licenseSettings.ValidateOnStartup)
        {
            logger.LogWarning("License validation is turned off (LicenseManagement:ValidateOnStartup = false).");
            return;
        }

        if (string.IsNullOrWhiteSpace(licenseSettings.LicenseKey))
        {
            logger.LogWarning(
                "No license key configured (LicenseManagement:LicenseKey). Using ProductSettings OrganizationId {OrganizationId} and ProductId {ProductId} without a license check.",
                productSettings.OrganizationId, productSettings.ProductId);
            licenseContext.OrganizationId = productSettings.OrganizationId;
            licenseContext.ProductId = productSettings.ProductId;
            licenseContext.Message = "No license key configured.";
            return;
        }

        logger.LogInformation("Validating license key...");

        LicenseValidationResponse result;
        try
        {
            var client = serviceProvider.GetRequiredService<ILicenseClient>();
            result = await client.ValidateAsync(licenseSettings.LicenseKey, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not reach the license endpoint.");
            throw new InvalidOperationException("License validation failed: the Platform API could not be reached. See logs for details.", ex);
        }

        if (!result.IsValid || result.OrganizationId is null || result.ProductId is null)
        {
            logger.LogError("License key rejected: {Message}", result.ValidationMessage);
            throw new InvalidOperationException($"License validation failed: {result.ValidationMessage}");
        }

        if ((productSettings.OrganizationId != 0 && productSettings.OrganizationId != result.OrganizationId)
            || (productSettings.ProductId != 0 && productSettings.ProductId != result.ProductId))
        {
            logger.LogWarning(
                "ProductSettings ids ({ConfigOrg}/{ConfigProduct}) differ from the license ({LicenseOrg}/{LicenseProduct}); the license wins.",
                productSettings.OrganizationId, productSettings.ProductId, result.OrganizationId, result.ProductId);
        }

        productSettings.OrganizationId = result.OrganizationId.Value;
        productSettings.ProductId = result.ProductId.Value;

        licenseContext.IsValidated = true;
        licenseContext.OrganizationId = result.OrganizationId.Value;
        licenseContext.ProductId = result.ProductId.Value;
        licenseContext.PermissionLevel = result.PermissionLevel;
        licenseContext.ProductNavigation = result.ProductNavigation;
        licenseContext.ValidatedAtUtc = DateTime.UtcNow;
        licenseContext.Message = result.ValidationMessage;

        logger.LogInformation(
            "License valid: OrganizationId {OrganizationId}, ProductId {ProductId}, permission level {PermissionLevel}.",
            result.OrganizationId, result.ProductId, result.PermissionLevel);
    }
}
