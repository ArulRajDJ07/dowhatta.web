using DoWhatta.Web.Platform.Service.Extension;
using DoWhatta.Web.Platform.Service.Models;
using DoWhatta.Web.Platform.Service.Settings;

namespace DoWhatta.Web.Studio.Services;

/// <summary>
/// Re-checks the license in the background: every LicenseManagement:RecheckHours (default 24) while it is valid,
/// every RetryMinutes (default 5) while the API can't be reached, and hourly while the key is rejected.
/// The start-up check in Program.cs runs first; this service only handles the checks after it.
/// </summary>
public class LicenseRecheckService(
    IServiceProvider serviceProvider,
    LicenseContext licenseContext,
    LicenseSettings licenseSettings,
    ILogger<LicenseRecheckService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!licenseSettings.ValidateOnStartup || string.IsNullOrWhiteSpace(licenseSettings.LicenseKey))
            return; // nothing to re-check

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(NextDelay(licenseContext.Status), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                using var scope = serviceProvider.CreateScope();
                var before = licenseContext.Status;
                var after = await scope.ServiceProvider.ValidateLicenseAsync(stoppingToken);
                if (before != after)
                    logger.LogWarning("License status changed from {Before} to {After}: {Message}", before, after, licenseContext.Message);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "License re-check failed unexpectedly; will try again.");
            }
        }
    }

    private TimeSpan NextDelay(LicenseStatus status) => status switch
    {
        LicenseStatus.Valid => TimeSpan.FromHours(Math.Max(0.1, licenseSettings.RecheckHours)),
        LicenseStatus.Unreachable => TimeSpan.FromMinutes(Math.Max(1, licenseSettings.RetryMinutes)),
        _ => TimeSpan.FromHours(1)
    };
}
