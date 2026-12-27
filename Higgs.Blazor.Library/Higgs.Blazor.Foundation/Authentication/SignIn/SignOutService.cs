using System.Net.Http.Json;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Foundation.Session.Storage;
using Microsoft.Extensions.Logging;

namespace Higgs.Blazor.Foundation.Authentication.SignIn;

public interface ISignOutService
{
    /// <summary>
    /// Signs the user out: revokes the refresh token on the server (best effort), clears the session context
    /// and everything the app stored in the browser, and raises <see cref="SignedOut"/> so app services can
    /// drop their caches. Navigate with forceLoad afterwards to start from a clean circuit.
    /// </summary>
    Task SignOutAsync(CancellationToken cancellationToken = default);

    /// <summary>Raised after signing out, for services that cache per-user data (menus, runtime snapshot, ...).</summary>
    event Func<Task>? SignedOut;
}

public class SignOutService(
    IDoWhattaContextService appContext,
    BrowserStorage browserStorage,
    ILogger<SignOutService> logger) : ISignOutService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public event Func<Task>? SignedOut;

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        try { await appContext.InitializeAsync(); }
        catch (InvalidOperationException) { /* prerendering */ }

        var context = appContext.Current;
        await RevokeAsync(context, cancellationToken);

        // Storage first, then the context: a read of the stored session that is still in flight is dropped by the
        // ClearContext below, and none can start from storage that is already empty.
        try { await browserStorage.Clear(); }
        catch (Exception ex) { logger.LogWarning(ex, "Couldn't clear browser storage while signing out."); }
        appContext.ClearContext();

        if (SignedOut != null)
            foreach (var handler in SignedOut.GetInvocationList().Cast<Func<Task>>())
            {
                try { await handler(); }
                catch (Exception ex) { logger.LogWarning(ex, "A SignedOut handler failed."); }
            }
    }

    /// <summary>The refresh token can't be used again after this (the API answers 204, also for an unknown token).</summary>
    private async Task RevokeAsync(DoWhattaContext? context, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(context?.RefreshToken)) return;
        var url = RevokeUrl(context);
        if (url == null) return;
        try
        {
            using var response = await Http.PostAsJsonAsync(url, new { refreshToken = context.RefreshToken }, ct);
            if (!response.IsSuccessStatusCode)
                logger.LogInformation("Revoking the refresh token returned {Status}; signing out locally anyway.", (int)response.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogInformation(ex, "Couldn't reach the server to revoke the refresh token; signing out locally anyway.");
        }
    }

    private static string? RevokeUrl(DoWhattaContext context)
    {
        if (!string.IsNullOrWhiteSpace(context.RefreshTokenUrl))
            return context.RefreshTokenUrl
                .Replace("/refreshtoken", "/revoketoken", StringComparison.OrdinalIgnoreCase)
                .Replace("/acquiretoken", "/revoketoken", StringComparison.OrdinalIgnoreCase);
        return string.IsNullOrWhiteSpace(context.TenantApiUrl) ? null : context.TenantApiUrl.TrimEnd('/') + "/user/revoketoken";
    }
}
