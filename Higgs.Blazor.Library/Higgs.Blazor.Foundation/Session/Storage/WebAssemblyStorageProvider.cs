using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace Higgs.Blazor.Foundation.Session.Storage
{
    /// <summary>
    /// WebAssembly storage implementation using localStorage via JS Interop
    /// </summary>
    public class WebAssemblyStorageProvider : IStorageProvider
    {
        private readonly IJSRuntime _jsRuntime;

        public WebAssemblyStorageProvider(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime ?? throw new ArgumentNullException(nameof(jsRuntime));
        }

        public async Task<string> GetItemAsync(string key)
        {
            return await _jsRuntime.InvokeAsync<string>("localStorage.getItem", key);
        }

        public async Task<T> GetItemAsync<T>(string key)
        {
            var serializedValue = await GetItemAsync(key);
            if (string.IsNullOrWhiteSpace(serializedValue))
                return default;

            return JsonSerializer.Deserialize<T>(serializedValue);
        }

        public async Task SetItemAsync(string key, string value)
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", key, value);
        }

        public async Task SetItemAsync<T>(string key, T value)
        {
            var serializedValue = JsonSerializer.Serialize(value);
            await SetItemAsync(key, serializedValue);
        }

        public async Task RemoveItemAsync(string key)
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", key);
        }

        public async Task ClearAsync()
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.clear");
        }
    }
}
