using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.ProductApi;

namespace DoWhatta.Web.Products.KonnetIN.Core.Runtime
{
    // Runtime shapes come from the API's own DTOs (DoWhatta.Platform.DTO package):
    //   GET api/product/runtime/context?organizationId&productId&platform -> ApplicationRuntimeContextDto
    //   GET api/product/runtime/snapshot/active?organizationId&productId  -> ApplicationContextSnapshotDto

    /// <summary>A page resolved from the snapshot together with the feature it belongs to.</summary>
    public record RuntimePageMatch(FeatureDto Feature, PageDto Page);

    public interface IRuntimeService
    {
        bool IsConfigured { get; }
        Task<ApplicationRuntimeContextDto?> GetContextAsync(string platform, bool refresh = false);
        Task<ApplicationContextSnapshotDto?> GetSnapshotAsync(bool refresh = false);
        /// <summary>Route to open after login, without a leading slash; null when the runtime can't be reached.</summary>
        Task<string?> GetLandingRouteAsync(string platform);
        Task<RuntimePageMatch?> FindPageAsync(string route);
        /// <summary>GET a Product API path named by a section's OnLoad workflow; org/product are added when missing.</summary>
        Task<JsonElement?> GetDataAsync(string apiPath);
        void Clear();
    }

    /// <summary>
    /// Reads the published runtime context and snapshot from the Product API with the signed-in user's token.
    /// Scoped: one cache per circuit / signed-in user.
    /// </summary>
    public class RuntimeService : IRuntimeService
    {
        private readonly IProductApiClient _api;

        private readonly Dictionary<string, ApplicationRuntimeContextDto> _contexts = new(StringComparer.OrdinalIgnoreCase);
        private ApplicationContextSnapshotDto? _snapshot;

        public RuntimeService(IProductApiClient api)
        {
            _api = api;
        }

        public bool IsConfigured => _api.IsConfigured;

        public async Task<ApplicationRuntimeContextDto?> GetContextAsync(string platform, bool refresh = false)
        {
            if (!refresh && _contexts.TryGetValue(platform, out var cached)) return cached;
            var ctx = await GetAsync<ApplicationRuntimeContextDto>(
                _api.WithProduct($"api/product/runtime/context?platform={Uri.EscapeDataString(platform)}"));
            if (ctx != null) _contexts[platform] = ctx;
            return ctx;
        }

        public async Task<ApplicationContextSnapshotDto?> GetSnapshotAsync(bool refresh = false)
        {
            if (!refresh && _snapshot != null) return _snapshot;
            _snapshot = await GetAsync<ApplicationContextSnapshotDto>(_api.WithProduct("api/product/runtime/snapshot/active")) ?? _snapshot;
            return _snapshot;
        }

        public async Task<string?> GetLandingRouteAsync(string platform)
        {
            var ctx = await GetContextAsync(platform, refresh: true);
            if (ctx == null) return null;

            var landing = Normalize(ctx.ApplicationState?.LandingRoute);
            if (landing != null && await FindPageAsync(landing) != null) return landing;

            // Landing page missing from the snapshot: fall back to the first menu the user can open.
            var firstMenu = ctx.NavigationModel.Items
                .Where(i => i.IsVisible && !string.IsNullOrWhiteSpace(i.Route))
                .OrderBy(i => ParentOrder(ctx, i)).ThenBy(i => i.DisplayOrder)
                .Select(i => Normalize(i.Route))
                .FirstOrDefault();
            return firstMenu ?? landing;
        }

        public async Task<RuntimePageMatch?> FindPageAsync(string route)
        {
            var key = Normalize(route);
            if (key == null) return null;
            var snapshot = await GetSnapshotAsync();
            if (snapshot == null) return null;
            foreach (var feature in snapshot.Features)
                foreach (var page in feature.Pages)
                    if (string.Equals(Normalize(page.Route), key, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(Normalize(page.Key), key, StringComparison.OrdinalIgnoreCase))
                        return new RuntimePageMatch(feature, page);
            return null;
        }

        public async Task<JsonElement?> GetDataAsync(string apiPath)
        {
            if (string.IsNullOrWhiteSpace(apiPath) || apiPath.Contains("://")) return null; // only Product API paths
            using var doc = await GetAsync<JsonDocument>(_api.WithProduct(apiPath.TrimStart('/')));
            return doc?.RootElement.Clone();
        }

        public void Clear()
        {
            _contexts.Clear();
            _snapshot = null;
        }

        public static string? Normalize(string? route)
            => string.IsNullOrWhiteSpace(route) ? null : route.Trim().Trim('/');

        private static int ParentOrder(ApplicationRuntimeContextDto ctx, NavigationItemDto item)
            => item.ParentId == null ? item.DisplayOrder
               : ctx.NavigationModel.Items.FirstOrDefault(p => p.Id == item.ParentId)?.DisplayOrder ?? int.MaxValue;

        // The shared client logs failures and never throws; the runtime treats any failure as "not available".
        private async Task<T?> GetAsync<T>(string path) where T : class
            => (await _api.GetAsync<T>(path)).Value;
    }
}
