using System.Collections.Concurrent;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Product;
using DoWhatta.Web.Platform.Service.ProductApi;
using Microsoft.Extensions.Logging;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// The pages anyone may open before signing in (sign-up and onboarding screens), from the anonymous
    /// public snapshot (GET api/product/runtime/public/snapshot): pages with no role, their menus, the roles
    /// (key, name, landing) for a role picker, and the product landing route. Shared by every product.
    /// </summary>
    public interface IPublicRuntime
    {
        /// <summary>The public view for a platform, or null when it can't be loaded (see the log).</summary>
        Task<RuntimeView?> GetAsync(string platform, CancellationToken cancellationToken = default);

        /// <summary>A public page for a route (snapshot has it and it names no role), or null.</summary>
        Task<RuntimePageRef?> FindPageAsync(string platform, string? route, CancellationToken cancellationToken = default);

        /// <summary>
        /// Where "Sign up" goes: the public start page (the product's onboarding) as an /app path, or null when the product
        /// publishes no page anyone may open, so the sign-in page keeps its own sign-up.
        /// </summary>
        async Task<string?> SignUpPathAsync(string platform, CancellationToken cancellationToken = default)
            => SignUpPath(await GetAsync(platform, cancellationToken));

        /// <summary>The /app path of a public view's start page, or null (see <see cref="SignUpPathAsync"/>).</summary>
        static string? SignUpPath(RuntimeView? publicView)
            => publicView?.LandingRoute is { } route ? "/app/" + route : null;
    }

    /// <summary>Server-wide cache of public snapshots per organization, product and platform, kept for a short time.</summary>
    public sealed class PublicSnapshotCache
    {
        internal readonly ConcurrentDictionary<(long Org, long Product, string Platform), (ApplicationContextSnapshotDto Snapshot, DateTimeOffset At)> Entries = new();

        /// <summary>How long a public snapshot is reused (DoWhattaRuntime:PublicSnapshotCacheSeconds, default 300).</summary>
        public TimeSpan Lifetime { get; init; } = TimeSpan.FromMinutes(5);
    }

    public sealed class PublicRuntime : IPublicRuntime
    {
        private readonly IProductApiClient _api;
        private readonly IProductContext _product;
        private readonly PublicSnapshotCache _cache;
        private readonly ILogger<PublicRuntime> _logger;
        private readonly TimeProvider _time;

        public PublicRuntime(IProductApiClient api, IProductContext product, PublicSnapshotCache cache, ILogger<PublicRuntime> logger, TimeProvider? time = null)
        {
            _api = api;
            _product = product;
            _cache = cache;
            _logger = logger;
            _time = time ?? TimeProvider.System;
        }

        public async Task<RuntimeView?> GetAsync(string platform, CancellationToken cancellationToken = default)
        {
            var key = ((long)_product.OrganizationId, (long)_product.ProductId, platform.ToLowerInvariant());
            var now = _time.GetUtcNow();
            if (_cache.Entries.TryGetValue(key, out var hit) && now - hit.At < _cache.Lifetime)
                return RuntimeView.ForPublic(platform, hit.Snapshot);

            var result = await _api.GetPublicAsync<ApplicationContextSnapshotDto>(
                _api.WithProduct($"api/product/runtime/public/snapshot?platform={Uri.EscapeDataString(platform)}"), cancellationToken);
            if (!result.Succeeded || result.Value == null)
            {
                _logger.LogWarning("Public snapshot for {Platform} couldn't be loaded: {Status} {Code}.", platform, result.Status, result.StatusCode);
                // A stale copy is better than no sign-up page.
                return hit.Snapshot != null ? RuntimeView.ForPublic(platform, hit.Snapshot) : null;
            }

            _cache.Entries[key] = (result.Value, now);
            var view = RuntimeView.ForPublic(platform, result.Value);
            _logger.LogInformation("Public snapshot for {Platform} loaded: snapshot {SnapshotId}, {Pages} open pages, landing {Landing}.",
                platform, view.SnapshotId, result.Value.Features.Sum(f => f.Pages.Count), view.LandingRoute ?? "-");
            return view;
        }

        public async Task<RuntimePageRef?> FindPageAsync(string platform, string? route, CancellationToken cancellationToken = default)
            => (await GetAsync(platform, cancellationToken))?.FindOpenPage(route);
    }
}
