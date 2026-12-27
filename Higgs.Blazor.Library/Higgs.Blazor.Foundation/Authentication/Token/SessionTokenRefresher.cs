using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Higgs.Blazor.Foundation.Constants;
using Higgs.Blazor.Foundation.Constants.Api;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Foundation.Session.Storage;
using Microsoft.Extensions.Logging;

namespace Higgs.Blazor.Foundation.Authentication.Token;

/// <summary>
/// Keeps the signed-in user's access token fresh. One per circuit (scoped).
/// </summary>
public interface ISessionTokenRefresher
{
    /// <summary>
    /// Exchanges the stored refresh token for a new token pair and saves it (context + browser storage).
    /// <paramref name="failedToken"/> is the access token the caller just used: when another call has already
    /// refreshed it, this returns true without spending the (single-use) refresh token again.
    /// Returns false when it couldn't refresh. <paramref name="rejected"/> says the API refused
    /// <paramref name="failedToken"/> (401): only then does a failed refresh end the session and raise
    /// <see cref="SessionExpired"/>. An early refresh (token still valid) that fails changes nothing.
    /// </summary>
    Task<bool> RefreshAsync(string? failedToken, bool rejected = true, CancellationToken cancellationToken = default);

    /// <summary>True when the JWT expires within <paramref name="margin"/>; false when it has no readable expiry.</summary>
    bool IsExpiringSoon(string? token, TimeSpan margin);

    /// <summary>How long before expiry to refresh (SessionStorage:RefreshMarginSeconds, default 60).</summary>
    TimeSpan RefreshMargin { get; }

    /// <summary>Raised once when a refresh fails: the session is over and the user must sign in again.</summary>
    event Func<Task>? SessionExpired;
}

public class SessionTokenRefresher(
    IDoWhattaContextService appContext,
    BrowserStorage browserStorage,
    SessionStorageOptions options,
    ILogger<SessionTokenRefresher> logger) : ISessionTokenRefresher
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly SemaphoreSlim _gate = new(1, 1);

    public event Func<Task>? SessionExpired;

    public TimeSpan RefreshMargin => TimeSpan.FromSeconds(Math.Max(0, options.RefreshMarginSeconds));

    public async Task<bool> RefreshAsync(string? failedToken, bool rejected = true, CancellationToken cancellationToken = default)
    {
        // A token that has already expired is as good as rejected.
        rejected = rejected || ReadExpiry(failedToken) is { } exp && exp <= DateTimeOffset.UtcNow;
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var context = appContext.Current;
            // Someone else refreshed while we waited: use their token.
            if (context != null && !string.IsNullOrWhiteSpace(context.Token) && failedToken != null && context.Token != failedToken)
                return true;

            // Another tab may have rotated the pair (each refresh token works once): take the stored one.
            if (context != null && await AdoptStoredPairAsync(context) && context.Token != failedToken && !IsExpiringSoon(context.Token, RefreshMargin))
                return true;

            var url = RefreshUrl(context);
            if (context == null || string.IsNullOrWhiteSpace(context.RefreshToken) || url == null)
            {
                logger.LogInformation("No refresh token or refresh URL: the user has to sign in again.");
                if (rejected) await RaiseExpiredAsync();
                return false;
            }

            var usedRefreshToken = context.RefreshToken;
            var response = await Http.PostAsJsonAsync(url, new { refreshToken = usedRefreshToken }, cancellationToken);
            // The user signed in again or out while this ran: the answer belongs to a session that is over. Writing it
            // would put the old user's tokens over the new session (or save a signed-out session again).
            if (IsSuperseded(context, usedRefreshToken))
            {
                logger.LogInformation("The session changed during the token refresh; the result is dropped.");
                return false;
            }
            if (!response.IsSuccessStatusCode)
            {
                logger.LogInformation("Token refresh returned {Status}: the user has to sign in again.", (int)response.StatusCode);
                if (rejected) await RaiseExpiredAsync();
                return false;
            }

            var pair = await response.Content.ReadFromJsonAsync<TokenPair>(new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
            if (IsSuperseded(context, usedRefreshToken))
                return false;
            if (string.IsNullOrWhiteSpace(pair?.Token))
            {
                if (rejected) await RaiseExpiredAsync();
                return false;
            }

            context.Token = pair.Token;
            context.RefreshToken = pair.RefreshToken ?? context.RefreshToken;
            logger.LogInformation("Access token refreshed; it now expires at {Expiry:u}.", ReadExpiry(pair.Token));
            try
            {
                await browserStorage.Set(AppSetting.AppContext, JsonSerializer.Serialize(context));
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                // Prerendering / circuit gone: the in-memory token still works for this circuit.
                logger.LogDebug(ex, "Couldn't save the refreshed token to browser storage.");
            }
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            // Server unreachable: not a reason to sign the user out; the caller reports the failure.
            logger.LogWarning(ex, "Token refresh couldn't reach the server.");
            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    private bool IsSuperseded(DoWhattaContext context, string? usedRefreshToken)
        => !ReferenceEquals(appContext.Current, context) || context.RefreshToken != usedRefreshToken;

    public bool IsExpiringSoon(string? token, TimeSpan margin)
    {
        var exp = ReadExpiry(token);
        return exp != null && exp.Value <= DateTimeOffset.UtcNow.Add(margin);
    }

    /// <summary>Copies a newer token pair saved by another tab into this circuit's context. True when it did.</summary>
    private async Task<bool> AdoptStoredPairAsync(DoWhattaContext context)
    {
        try
        {
            var stored = await browserStorage.Get<DoWhattaContext>(AppSetting.AppContext);
            if (stored == null || string.IsNullOrWhiteSpace(stored.Token) || string.IsNullOrWhiteSpace(stored.RefreshToken)
                || stored.RefreshToken == context.RefreshToken)
                return false;
            // Another tab signed in as someone else: that pair is not ours to take.
            if (!string.IsNullOrWhiteSpace(stored.User?.Email) && !string.IsNullOrWhiteSpace(context.User?.Email)
                && !string.Equals(stored.User.Email, context.User.Email, StringComparison.OrdinalIgnoreCase))
                return false;
            context.Token = stored.Token;
            context.RefreshToken = stored.RefreshToken;
            logger.LogInformation("Using the token pair another tab refreshed.");
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or JsonException)
        {
            return false; // prerendering or unreadable: refresh with what this circuit has
        }
    }

    private async Task RaiseExpiredAsync()
    {
        if (SessionExpired == null) return;
        foreach (var handler in SessionExpired.GetInvocationList().Cast<Func<Task>>())
        {
            try { await handler(); }
            catch (Exception ex) { logger.LogWarning(ex, "A SessionExpired handler failed."); }
        }
    }

    private static string? RefreshUrl(DoWhattaContext? context)
    {
        if (context == null) return null;
        // Older sign-ins stored the acquiretoken URL here; that needs a password, so use the refresh endpoint next to it.
        if (!string.IsNullOrWhiteSpace(context.RefreshTokenUrl))
            return context.RefreshTokenUrl.Replace("/acquiretoken", "/refreshtoken", StringComparison.OrdinalIgnoreCase);
        return string.IsNullOrWhiteSpace(context.TenantApiUrl) ? null : context.TenantApiUrl.TrimEnd('/') + "/" + Schema.RefreshToken;
    }

    /// <summary>Reads the "exp" claim of a JWT without validating it (the API does that).</summary>
    public static DateTimeOffset? ReadExpiry(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var parts = token.Split('.');
        if (parts.Length < 2) return null;
        try
        {
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
            return doc.RootElement.TryGetProperty("exp", out var exp) && exp.TryGetInt64(out var seconds)
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : null;
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            return null;
        }
    }

    private sealed record TokenPair(string? Token, string? RefreshToken);
}
