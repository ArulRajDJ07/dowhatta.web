using System.Text.Json;
using DoWhatta.Web.Platform.Service.ProductApi;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>Sends a list item's button request (built by RuntimeListRules) to the Product API.</summary>
    public interface IRuntimeItemActions
    {
        /// <summary>Null when it worked; otherwise the message to show.</summary>
        Task<string?> RunAsync(HiggsItemAction action, CancellationToken cancellationToken = default);
    }

    public sealed class RuntimeItemActions : IRuntimeItemActions
    {
        private readonly IProductApiClient _api;

        public RuntimeItemActions(IProductApiClient api) => _api = api;

        public async Task<string?> RunAsync(HiggsItemAction action, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(action.Url) || action.Url.Contains("://") || action.Url.StartsWith("//"))
                return "This action isn't set up correctly.";
            object? body = null;
            if (!string.IsNullOrWhiteSpace(action.BodyJson))
            {
                using var doc = JsonDocument.Parse(action.BodyJson);
                body = doc.RootElement.Clone();
            }
            var result = await _api.SendAsync<JsonElement>(new HttpMethod(action.Method), _api.WithProduct(action.Url.TrimStart('/')), body, cancellationToken);
            return result.Succeeded ? null : result.Message ?? "That didn't work. Please try again.";
        }
    }
}
