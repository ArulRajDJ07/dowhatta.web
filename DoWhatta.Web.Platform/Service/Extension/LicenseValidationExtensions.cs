using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.Web.Platform.Service.Models;
using DoWhatta.Web.Platform.Service.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DoWhatta.Web.Platform.Service.Extension;

/// <summary>
/// License check. Works from any host type (Web, Console, Worker, MAUI).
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
        services.AddSingleton<Product.IProductContext, Product.ProductContext>();
        services.AddHttpClient<ILicenseClient, LicenseClient>(client => client.Timeout = TimeSpan.FromSeconds(30));
        return services;
    }

    /// <summary>
    /// Checks the configured license key against the Platform API and records the outcome in LicenseContext.
    /// It never throws: the host decides what a blocked license means (the web app shows a license page).
    /// <list type="bullet">
    /// <item>Valid: IProductContext uses the organization and product from the key (ProductSettings ids are ignored).</item>
    /// <item>No key configured: warns and IProductContext falls back to the ProductSettings ids, unless
    /// LicenseManagement:RequireKey is true, which makes it a license problem (status Invalid).</item>
    /// <item>Rejected key: status Invalid (blocked).</item>
    /// <item>API unreachable: keeps an earlier Valid result if there is one; otherwise status Unreachable (blocked).</item>
    /// </list>
    /// </summary>
    public static async Task<LicenseStatus> ValidateLicenseAsync(this IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("LicenseValidation");
        var licenseSettings = serviceProvider.GetRequiredService<LicenseSettings>();
        var productSettings = serviceProvider.GetRequiredService<ProductSettings>();
        var licenseContext = serviceProvider.GetRequiredService<LicenseContext>();

        licenseContext.LastCheckedUtc = DateTime.UtcNow;

        if (!licenseSettings.ValidateOnStartup)
        {
            logger.LogWarning("License validation is turned off (LicenseManagement:ValidateOnStartup = false).");
            licenseContext.Status = LicenseStatus.Disabled;
            licenseContext.OrganizationId = productSettings.OrganizationId;
            licenseContext.ProductId = productSettings.ProductId;
            licenseContext.Message = "License validation is turned off.";
            return licenseContext.Status;
        }

        if (string.IsNullOrWhiteSpace(licenseSettings.LicenseKey) && licenseSettings.RequireKey)
        {
            logger.LogError("No license key configured and LicenseManagement:RequireKey is true.");
            licenseContext.Status = LicenseStatus.Invalid;
            licenseContext.Message = "No license key is configured for this app.";
            return licenseContext.Status;
        }

        if (string.IsNullOrWhiteSpace(licenseSettings.LicenseKey))
        {
            logger.LogWarning(
                "No license key configured (LicenseManagement:LicenseKey). Using ProductSettings OrganizationId {OrganizationId} and ProductId {ProductId} without a license check.",
                productSettings.OrganizationId, productSettings.ProductId);
            licenseContext.Status = LicenseStatus.NotConfigured;
            licenseContext.OrganizationId = productSettings.OrganizationId;
            licenseContext.ProductId = productSettings.ProductId;
            licenseContext.Message = "No license key configured.";
            return licenseContext.Status;
        }

        logger.LogInformation("Validating license key...");

        LicenseValidationResponse result;
        try
        {
            var client = serviceProvider.GetRequiredService<ILicenseClient>();
            result = await client.ValidateAsync(licenseSettings.LicenseKey, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return Unreachable(licenseContext, logger, ex, "The Platform API could not be reached.");
        }

        // A non-success HTTP answer comes back as IsValid = false with no ids: treat it as "couldn't check",
        // not as a rejected key, so a short API outage doesn't lock out a licensed app.
        if (!result.IsValid && result.OrganizationId is null && result.ProductId is null && result.LicenseKey is null
            && result.ValidationMessage.StartsWith("License endpoint", StringComparison.Ordinal))
        {
            return Unreachable(licenseContext, logger, null, result.ValidationMessage);
        }

        if (!result.IsValid || result.OrganizationId is null || result.ProductId is null)
        {
            logger.LogError("License key rejected: {Message}", result.ValidationMessage);
            licenseContext.Status = LicenseStatus.Invalid;
            licenseContext.Message = string.IsNullOrWhiteSpace(result.ValidationMessage)
                ? "The license key was rejected."
                : result.ValidationMessage;
            return licenseContext.Status;
        }

        if ((productSettings.OrganizationId != 0 && productSettings.OrganizationId != result.OrganizationId)
            || (productSettings.ProductId != 0 && productSettings.ProductId != result.ProductId))
        {
            logger.LogWarning(
                "ProductSettings ids ({ConfigOrg}/{ConfigProduct}) differ from the license ({LicenseOrg}/{LicenseProduct}); the license wins.",
                productSettings.OrganizationId, productSettings.ProductId, result.OrganizationId, result.ProductId);
        }

        // ProductSettings stays as configured; IProductContext reads the ids from LicenseContext.
        licenseContext.Status = LicenseStatus.Valid;
        licenseContext.OrganizationId = result.OrganizationId.Value;
        licenseContext.ProductId = result.ProductId.Value;
        licenseContext.PermissionLevel = result.PermissionLevel;
        licenseContext.ProductNavigation = result.ProductNavigation;
        licenseContext.ValidatedAtUtc = DateTime.UtcNow;
        licenseContext.Message = result.ValidationMessage;

        logger.LogInformation(
            "License valid: OrganizationId {OrganizationId}, ProductId {ProductId}, permission level {PermissionLevel}.",
            result.OrganizationId, result.ProductId, result.PermissionLevel);
        return licenseContext.Status;
    }

    private static LicenseStatus Unreachable(LicenseContext licenseContext, ILogger logger, Exception? ex, string message)
    {
        if (licenseContext.Status == LicenseStatus.Valid)
        {
            logger.LogWarning(ex, "License re-check could not reach the API ({Message}); keeping the result from {ValidatedAt:u}.",
                message, licenseContext.ValidatedAtUtc);
            return licenseContext.Status;
        }

        logger.LogError(ex, "License check could not reach the API: {Message}", message);
        licenseContext.Status = LicenseStatus.Unreachable;
        licenseContext.Message = message;
        return licenseContext.Status;
    }
}
