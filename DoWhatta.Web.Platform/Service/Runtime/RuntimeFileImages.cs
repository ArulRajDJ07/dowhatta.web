using DoWhatta.Web.Platform.Service.ProductApi;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Opens uploaded pictures for display: GET api/product/files/{id} with the signed-in user's token (the server lets
    /// the user read their own uploads, and the photos of apartments that are theirs or listed). Kept per circuit, so a
    /// picture shown on several cards or tabs is fetched once. Only .jpg and .png are shown; anything else, or a file
    /// the user may not open, shows nothing.
    /// </summary>
    public sealed class RuntimeFileImages : IHiggsFileImages
    {
        public const int MaxCached = 100;

        private readonly IProductApiClient _api;
        private readonly Dictionary<string, Task<string?>> _cache = new(StringComparer.OrdinalIgnoreCase);

        public RuntimeFileImages(IProductApiClient api) => _api = api;

        public Task<string?> DataUrlAsync(string fileId, CancellationToken cancellationToken = default)
        {
            // Ids are 32 hex digits; anything else never reaches the server.
            if (fileId is not { Length: 32 } || !fileId.All(Uri.IsHexDigit)) return Task.FromResult<string?>(null);
            lock (_cache)
            {
                if (_cache.TryGetValue(fileId, out var known)) return known;
                if (_cache.Count >= MaxCached) _cache.Clear();
                return _cache[fileId] = LoadAsync(fileId);
            }
        }

        private async Task<string?> LoadAsync(string fileId)
        {
            var result = await _api.GetAsync<ProductApiFileContent>($"api/product/files/{fileId}");
            if (result.Value is not { Content.Length: > 0 } file || file.ContentType is not ("image/jpeg" or "image/png"))
            {
                // A failure (offline, signed out) is not remembered, so the next card to ask tries again.
                lock (_cache) _cache.Remove(fileId);
                return null;
            }
            return $"data:{file.ContentType};base64,{Convert.ToBase64String(file.Content)}";
        }
    }
}
