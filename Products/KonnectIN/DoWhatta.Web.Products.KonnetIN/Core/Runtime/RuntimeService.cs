using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Product;
using Higgs.Blazor.Foundation.Session.Context;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DoWhatta.Web.Products.KonnetIN.Core.Runtime
{
    public interface IRuntimeService
    {
        bool IsConfigured { get; }
        Task<RuntimeContext?> GetContextAsync(string platform, bool refresh = false);
        Task<RuntimeSnapshot?> GetSnapshotAsync(bool refresh = false);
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
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
        private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

        private readonly IDoWhattaContextService _appContext;
        private readonly IProductContext _product;
        private readonly ILogger<RuntimeService> _logger;
        private readonly string? _baseUrl;

        private readonly Dictionary<string, RuntimeContext> _contexts = new(StringComparer.OrdinalIgnoreCase);
        private RuntimeSnapshot? _snapshot;

        public RuntimeService(IDoWhattaContextService appContext, IProductContext product, IConfiguration config, ILogger<RuntimeService> logger)
        {
            _appContext = appContext;
            _product = product;
            _logger = logger;
            var url = config["DoWhattaRuntime:ProductApiBaseUrl"];
            _baseUrl = string.IsNullOrWhiteSpace(url) ? null : url.TrimEnd('/') + "/";
        }

        public bool IsConfigured => _baseUrl != null;

        public async Task<RuntimeContext?> GetContextAsync(string platform, bool refresh = false)
        {
            if (!refresh && _contexts.TryGetValue(platform, out var cached)) return cached;
            var ctx = await GetAsync<RuntimeContext>(
                $"api/product/runtime/context?organizationId={_product.OrganizationId}&productId={_product.ProductId}&platform={Uri.EscapeDataString(platform)}");
            if (ctx != null) _contexts[platform] = ctx;
            return ctx;
        }

        public async Task<RuntimeSnapshot?> GetSnapshotAsync(bool refresh = false)
        {
            if (!refresh && _snapshot != null) return _snapshot;
            _snapshot = await GetAsync<RuntimeSnapshot>(
                $"api/product/runtime/snapshot/active?organizationId={_product.OrganizationId}&productId={_product.ProductId}") ?? _snapshot;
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
            var path = apiPath.TrimStart('/');
            var sep = path.Contains('?') ? "&" : "?";
            if (!path.Contains("organizationId=", StringComparison.OrdinalIgnoreCase))
                path += $"{sep}organizationId={_product.OrganizationId}&productId={_product.ProductId}";
            var doc = await GetAsync<JsonDocument>(path);
            return doc?.RootElement.Clone();
        }

        public void Clear()
        {
            _contexts.Clear();
            _snapshot = null;
        }

        public static string? Normalize(string? route)
            => string.IsNullOrWhiteSpace(route) ? null : route.Trim().Trim('/');

        private static int ParentOrder(RuntimeContext ctx, RuntimeNavItem item)
            => item.ParentId == null ? item.DisplayOrder
               : ctx.NavigationModel.Items.FirstOrDefault(p => p.Id == item.ParentId)?.DisplayOrder ?? int.MaxValue;

        private async Task<T?> GetAsync<T>(string path) where T : class
        {
            if (_baseUrl == null) return null;
            if (!_product.IsAvailable)
            {
                _logger.LogWarning("Runtime call {Path} skipped: no licensed organization/product ({Source}).", path, _product.Source);
                return null;
            }
            var token = _appContext.Current?.Token;
            if (string.IsNullOrWhiteSpace(token)) return null;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, _baseUrl + path);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await Http.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Runtime call {Path} returned {Status}", path, (int)response.StatusCode);
                    return null;
                }
                var body = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<T>(body, Json);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Runtime call {Path} failed", path);
                return null;
            }
        }
    }
}
