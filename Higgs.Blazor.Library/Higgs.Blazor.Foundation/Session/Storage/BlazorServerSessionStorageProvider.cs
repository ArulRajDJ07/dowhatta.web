using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace Higgs.Blazor.Foundation.Session.Storage
{
    /// <summary>
    /// Blazor Server storage implementation using sessionStorage via JS Interop
    /// This persists data across page refreshes within the same browser session
    /// </summary>
    public class BlazorServerSessionStorageProvider : IStorageProvider
    {
        private readonly IJSRuntime _jsRuntime;

        public BlazorServerSessionStorageProvider(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime ?? throw new ArgumentNullException(nameof(jsRuntime));
        }

        public async Task<string> GetItemAsync(string key)
        {
            try
            {
                return await _jsRuntime.InvokeAsync<string>("sessionStorage.getItem", key);
            }
            catch
            {
                // Return null if JS interop fails (e.g., during prerendering)
                return null;
            }
        }

        public async Task<T> GetItemAsync<T>(string key)
        {
            try
            {
                var serializedValue = await GetItemAsync(key);
                if (string.IsNullOrWhiteSpace(serializedValue))
                    return default;

                return JsonSerializer.Deserialize<T>(serializedValue);
            }
            catch
            {
                // Return default if retrieval or deserialization fails
                return default(T);
            }
        }

        public async Task SetItemAsync(string key, string value)
        {
            try
            {
                await _jsRuntime.InvokeVoidAsync("sessionStorage.setItem", key, value);
            }
            catch
            {
                // Ignore errors (e.g., if called during prerendering)
            }
        }

        public async Task SetItemAsync<T>(string key, T value)
        {
            try
            {
                var serializedValue = JsonSerializer.Serialize(value);
                await SetItemAsync(key, serializedValue);
            }
            catch
            {
                // Ignore errors (e.g., if called during prerendering)
            }
        }

        public async Task RemoveItemAsync(string key)
        {
            try
            {
                await _jsRuntime.InvokeVoidAsync("sessionStorage.removeItem", key);
            }
            catch
            {
                // Ignore errors
            }
        }

        public async Task ClearAsync()
        {
            try
            {
                await _jsRuntime.InvokeVoidAsync("sessionStorage.clear");
            }
            catch
            {
                // Ignore errors
            }
        }
    }
}
