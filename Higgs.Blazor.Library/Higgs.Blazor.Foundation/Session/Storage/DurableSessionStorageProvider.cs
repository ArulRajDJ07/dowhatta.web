using System.Text.Json;
using Higgs.Blazor.Foundation.Constants;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.JSInterop;

namespace Higgs.Blazor.Foundation.Session.Storage
{
    /// <summary>
    /// Blazor Server storage that keeps the sign-in (token, refresh token, user, preferences) across tabs and
    /// browser restarts. Those keys go to the browser's localStorage, encrypted with ASP.NET Core Data Protection
    /// (ProtectedLocalStorage), so script on the page can't read the token, and they expire after
    /// <see cref="SessionStorageOptions.RememberDays"/> days without use. Every other key stays in sessionStorage
    /// (per tab), as before.
    /// </summary>
    public class DurableSessionStorageProvider : IStorageProvider
    {
        private readonly ProtectedLocalStorage _localStorage;
        private readonly IJSRuntime _jsRuntime;
        private readonly SessionStorageOptions _options;

        public DurableSessionStorageProvider(ProtectedLocalStorage localStorage, IJSRuntime jsRuntime, SessionStorageOptions options)
        {
            _localStorage = localStorage ?? throw new ArgumentNullException(nameof(localStorage));
            _jsRuntime = jsRuntime ?? throw new ArgumentNullException(nameof(jsRuntime));
            _options = options ?? new SessionStorageOptions();
        }

        /// <summary>Keys kept across tabs and browser restarts.</summary>
        public static readonly IReadOnlySet<string> DurableKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            AppSetting.AppContext,
            AppSetting.CurrentUser,
            AppSetting.UserPreference,
            "Email"
        };

        private bool IsDurable(string key) => _options.RememberDays > 0 && DurableKeys.Contains(key);

        public async Task<string> GetItemAsync(string key)
        {
            if (!IsDurable(key))
                return await SessionGetAsync(key);

            try
            {
                var result = await _localStorage.GetAsync<StoredValue>(key);
                if (result.Success && result.Value is { } stored)
                {
                    if (stored.ExpiresUtc > DateTime.UtcNow)
                        return stored.Value;

                    await _localStorage.DeleteAsync(key); // expired
                    return null;
                }
            }
            catch (JSDisconnectedException) { return null; }
            catch (InvalidOperationException) { return null; } // prerendering: no JS yet
            catch
            {
                // Unreadable (for example the Data Protection keys changed): treat as signed out.
                await SafeDeleteAsync(key);
            }

            // Sign-ins saved before this change are in sessionStorage: move them over once.
            var legacy = await SessionGetAsync(key);
            if (!string.IsNullOrEmpty(legacy))
            {
                await SetItemAsync(key, legacy);
                await SessionRemoveAsync(key);
            }
            return legacy;
        }

        public async Task<T> GetItemAsync<T>(string key)
        {
            try
            {
                var serializedValue = await GetItemAsync(key);
                return string.IsNullOrWhiteSpace(serializedValue) ? default : JsonSerializer.Deserialize<T>(serializedValue);
            }
            catch
            {
                return default;
            }
        }

        public async Task SetItemAsync(string key, string value)
        {
            if (!IsDurable(key))
            {
                await SessionSetAsync(key, value);
                return;
            }

            try
            {
                // Each save restarts the expiry, so an active user stays signed in.
                await _localStorage.SetAsync(key, new StoredValue(value, DateTime.UtcNow.AddDays(_options.RememberDays)));
            }
            catch
            {
                // Ignore errors (e.g., if called during prerendering)
            }
        }

        public Task SetItemAsync<T>(string key, T value) => SetItemAsync(key, JsonSerializer.Serialize(value));

        public async Task RemoveItemAsync(string key)
        {
            if (IsDurable(key))
                await SafeDeleteAsync(key);
            await SessionRemoveAsync(key);
        }

        public async Task ClearAsync()
        {
            foreach (var key in DurableKeys)
                await SafeDeleteAsync(key);

            try { await _jsRuntime.InvokeVoidAsync("sessionStorage.clear"); }
            catch { /* Ignore errors */ }
        }

        private async Task SafeDeleteAsync(string key)
        {
            try { await _localStorage.DeleteAsync(key); }
            catch { /* Ignore errors */ }
        }

        private async Task<string> SessionGetAsync(string key)
        {
            try { return await _jsRuntime.InvokeAsync<string>("sessionStorage.getItem", key); }
            catch { return null; } // e.g. during prerendering
        }

        private async Task SessionSetAsync(string key, string value)
        {
            try { await _jsRuntime.InvokeVoidAsync("sessionStorage.setItem", key, value); }
            catch { /* Ignore errors */ }
        }

        private async Task SessionRemoveAsync(string key)
        {
            try { await _jsRuntime.InvokeVoidAsync("sessionStorage.removeItem", key); }
            catch { /* Ignore errors */ }
        }

        private sealed record StoredValue(string Value, DateTime ExpiresUtc);
    }

    /// <summary>Settings section "SessionStorage".</summary>
    public class SessionStorageOptions
    {
        /// <summary>
        /// Days a sign-in is remembered without use (sliding). 0 keeps the old behaviour: per tab, gone when the
        /// tab closes.
        /// </summary>
        public int RememberDays { get; set; } = 7;

        /// <summary>Refresh the access token this many seconds before it expires (default 60).</summary>
        public int RefreshMarginSeconds { get; set; } = 60;
    }
}
