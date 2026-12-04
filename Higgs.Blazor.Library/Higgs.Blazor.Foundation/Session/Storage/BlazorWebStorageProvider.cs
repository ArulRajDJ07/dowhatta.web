using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace Higgs.Blazor.Foundation.Session.Storage
{
    /// <summary>
    /// Blazor Web/Server storage implementation using in-memory scoped storage
    /// This is scoped per circuit, providing session-like behavior
    /// </summary>
    public class BlazorWebStorageProvider : IStorageProvider
    {
        private readonly Dictionary<string, string> _storage = new();

        public Task<string> GetItemAsync(string key)
        {
            _storage.TryGetValue(key, out var value);
            return Task.FromResult(value);
        }

        public Task<T> GetItemAsync<T>(string key)
        {
            try
            {
                if (_storage.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
                {
                    return Task.FromResult(JsonSerializer.Deserialize<T>(value));
                }
            }
            catch
            {
                // Return default if deserialization fails
            }
            return Task.FromResult(default(T));
        }

        public Task SetItemAsync(string key, string value)
        {
            _storage[key] = value;
            return Task.CompletedTask;
        }

        public Task SetItemAsync<T>(string key, T value)
        {
            var serializedValue = JsonSerializer.Serialize(value);
            _storage[key] = serializedValue;
            return Task.CompletedTask;
        }

        public Task RemoveItemAsync(string key)
        {
            _storage.Remove(key);
            return Task.CompletedTask;
        }

        public Task ClearAsync()
        {
            _storage.Clear();
            return Task.CompletedTask;
        }
    }
}
