
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Higgs.Blazor.Foundation.Session.Storage
{
    public class BrowserStorage
    {
        private readonly IStorageProvider _storageProvider;

        public BrowserStorage(IStorageProvider storageProvider)
        {
            _storageProvider = storageProvider ?? throw new ArgumentNullException(nameof(storageProvider));
        }

        public async Task Clear()
        {
            await _storageProvider.ClearAsync();
        }

        public async Task Delete(string key)
        {
            await _storageProvider.RemoveItemAsync(key);
        }

        public async Task<T> Get<T>(string key)
        {
            return await _storageProvider.GetItemAsync<T>(key);
        }

        public async Task<string> Get(string key)
        {
            return await _storageProvider.GetItemAsync(key);
        }

        public async Task Set(string key, string value)
        {
            await _storageProvider.SetItemAsync(key, value);
        }
    }
}
