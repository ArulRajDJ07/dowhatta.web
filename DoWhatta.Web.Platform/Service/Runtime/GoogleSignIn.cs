using System.Text.Json;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Sign-in with a Google account, for every product's login page. The Platform API says whether it is switched on
    /// (GET api/platform/onboarding/google/config) and checks the Google ID token (POST .../google); the token pair it returns is
    /// saved as the session exactly like a password or OTP sign-in. Only existing accounts can sign in.
    /// </summary>
    public interface IGoogleSignIn
    {
        /// <summary>The public Google client id when Google sign-in is on, otherwise null (the button is then not shown).</summary>
        Task<string?> GetClientIdAsync(CancellationToken cancellationToken = default);

        /// <summary>Exchanges the ID token for a session. Null on success, otherwise the message to show.</summary>
        Task<string?> SignInAsync(string idToken, CancellationToken cancellationToken = default);
    }

    public sealed class GoogleSignIn : IGoogleSignIn
    {
        private const string BasePath = "/api/platform/onboarding/google";
        private readonly IRuntimePlatformApi _api;
        private readonly IRuntimeSignIn _signIn;
        private string? _clientId;
        private bool _loaded;

        public GoogleSignIn(IRuntimePlatformApi api, IRuntimeSignIn signIn)
        {
            _api = api;
            _signIn = signIn;
        }

        public async Task<string?> GetClientIdAsync(CancellationToken cancellationToken = default)
        {
            if (_loaded) return _clientId;
            var result = await _api.SendAsync(HttpMethod.Get, BasePath + "/config", null, cancellationToken);
            if (result.Status == ProductApi.ProductApiStatus.Ok)
            {
                _loaded = true;
                _clientId = ReadClientId(result.Value);
            }
            return _clientId;
        }

        /// <summary>The client id from the config reply, or null when it is off or malformed.</summary>
        public static string? ReadClientId(JsonElement reply)
        {
            if (reply.ValueKind != JsonValueKind.Object) return null;
            var enabled = reply.TryGetProperty("enabled", out var e) && e.ValueKind == JsonValueKind.True;
            var id = reply.TryGetProperty("clientId", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null;
            return enabled && !string.IsNullOrWhiteSpace(id) ? id : null;
        }

        public async Task<string?> SignInAsync(string idToken, CancellationToken cancellationToken = default)
        {
            var result = await _api.SendAsync(HttpMethod.Post, BasePath, new { idToken }, cancellationToken);
            if (result.Status != ProductApi.ProductApiStatus.Ok)
            {
                return result.Status == ProductApi.ProductApiStatus.Unreachable
                    ? "Could not reach the server. Try again."
                    : result.Problem?.Detail is { Length: > 0 } detail ? detail : "Google sign-in did not work. Try again.";
            }
            var v = result.Value;
            var token = v.ValueKind == JsonValueKind.Object && v.TryGetProperty("token", out var t) ? t.GetString() : null;
            var refresh = v.ValueKind == JsonValueKind.Object && v.TryGetProperty("refreshToken", out var r) ? r.GetString() : null;
            if (string.IsNullOrEmpty(token)) return "Google sign-in did not work. Try again.";
            return await _signIn.SignInAsync(token, refresh, EmailOf(idToken)) ? null : "Could not start your session. Try again.";
        }

        /// <summary>Email shown as the signed-in name: read from the ID token payload (the API already verified it).</summary>
        private static string? EmailOf(string idToken)
        {
            try
            {
                var part = idToken.Split('.')[1].Replace('-', '+').Replace('_', '/');
                part = part.PadRight(part.Length + (4 - part.Length % 4) % 4, '=');
                using var doc = JsonDocument.Parse(Convert.FromBase64String(part));
                return doc.RootElement.TryGetProperty("email", out var e) ? e.GetString() : null;
            }
            catch (Exception) { return null; }
        }
    }
}
