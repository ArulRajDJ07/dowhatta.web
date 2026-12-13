using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;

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
    /// Konnet's view of the runtime metadata. Context and snapshot come from the shared <see cref="IRuntimeSession"/>,
    /// which loads them once per sign-in; this service only adapts it for Konnet's pages.
    /// </summary>
    public class RuntimeService : IRuntimeService
    {
        private const string DefaultPlatform = "Mobile";
        private readonly IProductApiClient _api;
        private readonly IRuntimeSession _session;
        private string _lastPlatform = DefaultPlatform;

        public RuntimeService(IProductApiClient api, IRuntimeSession session)
        {
            _api = api;
            _session = session;
        }

        public bool IsConfigured => _api.IsConfigured;

        public async Task<ApplicationRuntimeContextDto?> GetContextAsync(string platform, bool refresh = false)
            => (await LoadAsync(platform, refresh))?.Context;

        public async Task<ApplicationContextSnapshotDto?> GetSnapshotAsync(bool refresh = false)
            => (await LoadAsync(_lastPlatform, refresh))?.Snapshot;

        public async Task<string?> GetLandingRouteAsync(string platform)
        {
            // Null both when the runtime can't be reached and when the user has no page: callers that need to tell
            // these apart (No access) read IRuntimeSession directly.
            return (await LoadAsync(platform, false))?.LandingRoute;
        }

        public async Task<RuntimePageMatch?> FindPageAsync(string route)
        {
            var match = (await LoadAsync(_lastPlatform, false))?.FindPage(route);
            return match == null ? null : new RuntimePageMatch(match.Feature, match.Page);
        }

        public async Task<JsonElement?> GetDataAsync(string apiPath)
        {
            if (string.IsNullOrWhiteSpace(apiPath) || apiPath.Contains("://")) return null; // only Product API paths
            using var doc = (await _api.GetAsync<JsonDocument>(_api.WithProduct(apiPath.TrimStart('/')))).Value;
            return doc?.RootElement.Clone();
        }

        public void Clear() => _session.Reset();

        public static string? Normalize(string? route) => RuntimeRoutes.Normalize(route);

        private async Task<RuntimeView?> LoadAsync(string platform, bool refresh)
        {
            _lastPlatform = string.IsNullOrWhiteSpace(platform) ? DefaultPlatform : platform;
            if (refresh) _session.Reset();
            return await _session.EnsureLoadedAsync(_lastPlatform);
        }
    }
}
