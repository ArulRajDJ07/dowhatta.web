using System.Threading.Tasks;

namespace Higgs.Blazor.Foundation.Session.Storage
{
    /// <summary>
    /// Common storage interface that abstracts storage operations across different hosting models
    /// </summary>
    public interface IStorageProvider
    {
        Task<string> GetItemAsync(string key);
        
        Task<T> GetItemAsync<T>(string key);
        
        Task SetItemAsync(string key, string value);
        
        Task SetItemAsync<T>(string key, T value);
        
        Task RemoveItemAsync(string key);
        
        Task ClearAsync();
    }
}
