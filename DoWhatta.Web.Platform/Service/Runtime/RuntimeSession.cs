using System.Diagnostics;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Product;
using DoWhatta.Web.Platform.Service.ProductApi;
using Higgs.Blazor.Foundation.Authentication.SignIn;
using Higgs.Blazor.Foundation.Authentication.Token;
using Microsoft.Extensions.Logging;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    public enum RuntimeSessionStatus { NotLoaded, Loading, Ready, Failed }

    /// <summary>A page of the snapshot with the feature it belongs to.</summary>
    public sealed record RuntimePageRef(FeatureDto Feature, PageDto Page);

    /// <summary>
    /// Everything the app needs from the published metadata for one platform, loaded once and indexed.
    /// Immutable once Ready: a new load (after sign-in, or a new snapshot) builds a new view.
    /// </summary>
    public sealed class RuntimeView
    {
        public RuntimeView(string platform, ApplicationRuntimeContextDto context, ApplicationContextSnapshotDto snapshot)
        {
            Platform = platform;
            Context = context;
            Snapshot = snapshot;

            foreach (var feature in snapshot.Features)
                foreach (var page in feature.Pages)
                {
                    var match = new RuntimePageRef(feature, page);
                    if (RuntimeRoutes.Normalize(page.Route) is { } route) _byRoute.TryAdd(route, match);
                    if (RuntimeRoutes.Normalize(page.Key) is { } key) _byKey.TryAdd(key, match);
                }

            // The context's navigation is already filtered for this user and platform by the API.
            var items = context.NavigationModel.Items;
            var order = items.ToDictionary(i => i.Id, i => i.DisplayOrder);
            Navigation = items
                .Where(i => i.IsVisible)
                .OrderBy(i => i.ParentId is { } p && order.TryGetValue(p, out var po) ? po : i.DisplayOrder)
                .ThenBy(i => i.ParentId.HasValue ? 1 : 0)
                .ThenBy(i => i.DisplayOrder)
                .ToList();
            Permissions = new HashSet<string>(context.PermissionModel.Permissions, StringComparer.OrdinalIgnoreCase);
            RoleKeys = new HashSet<string>(context.UserContext.RoleKeys, StringComparer.OrdinalIgnoreCase);
        }

        private readonly Dictionary<string, RuntimePageRef> _byRoute = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, RuntimePageRef> _byKey = new(StringComparer.OrdinalIgnoreCase);

        public string Platform { get; }
        public ApplicationRuntimeContextDto Context { get; }
        public ApplicationContextSnapshotDto Snapshot { get; }
        /// <summary>Visible menu items for the user on this platform, parents before their children, in display order.</summary>
        public IReadOnlyList<NavigationItemDto> Navigation { get; }
        public IReadOnlySet<string> Permissions { get; }
        public IReadOnlySet<string> RoleKeys { get; }
        public string SnapshotId => Context.SnapshotId;

        /// <summary>The page for a route or page key (leading/trailing slashes ignored); null when the snapshot has none.</summary>
        public RuntimePageRef? FindPage(string? routeOrKey)
        {
            var k = RuntimeRoutes.Normalize(routeOrKey);
            if (k == null) return null;
            return _byRoute.TryGetValue(k, out var m) ? m : _byKey.TryGetValue(k, out m) ? m : null;
        }

        /// <summary>
        /// True when the user may open the page: it names no roles (open to every signed-in user), or the user holds one.
        /// </summary>
        public bool CanOpen(PageDto page)
            => page.AllowedRoles.Count == 0 || page.AllowedRoles.Any(RoleKeys.Contains);

        /// <summary>The page for a route when the snapshot has it and the user may open it; else null.</summary>
        public RuntimePageRef? FindOpenPage(string? routeOrKey)
            => FindPage(routeOrKey) is { } m && CanOpen(m.Page) ? m : null;

        /// <summary>
        /// Where the user starts, the first of these that the snapshot has and the user may open:
        /// the context's landing route; the landing route of one of the user's roles (snapshot roles); the first item
        /// of the user's menu. Null when there is none: the user has no page on this platform (show No access).
        /// </summary>
        public string? LandingRoute => LandingCandidates().FirstOrDefault(r => FindOpenPage(r) != null);

        /// <summary>Why <see cref="LandingRoute"/> is what it is, for logs: "context", "role", "menu" or "none".</summary>
        public string LandingSource
        {
            get
            {
                var landing = LandingRoute;
                if (landing == null) return "none";
                if (landing == RuntimeRoutes.Normalize(Context.ApplicationState?.LandingRoute)) return "context";
                return RoleLandings().Contains(landing) ? "role" : "menu";
            }
        }

        private IEnumerable<string> LandingCandidates()
        {
            if (RuntimeRoutes.Normalize(Context.ApplicationState?.LandingRoute) is { } landing) yield return landing;
            foreach (var r in RoleLandings()) yield return r;
            foreach (var item in Navigation)
                if (RuntimeRoutes.Normalize(item.Route) is { } route) yield return route;
        }

        private IEnumerable<string> RoleLandings()
            => Snapshot.Roles
                .Where(r => RoleKeys.Contains(r.RoleKey))
                .Select(r => RuntimeRoutes.Normalize(r.LandingRoute))
                .OfType<string>();
    }

    public static class RuntimeRoutes
    {
        public static string? Normalize(string? route)
            => string.IsNullOrWhiteSpace(route) || route.Trim() == "/" ? null : route.Trim().Trim('/');
    }

    public interface IRuntimeSession
    {
        /// <summary>Status of the load for a platform ("Mobile", "Portal").</summary>
        RuntimeSessionStatus StatusOf(string platform);

        /// <summary>Why the last load failed (API status and a user message); null unless Failed.</summary>
        RuntimeLoadError? ErrorOf(string platform);

        /// <summary>The loaded view, or null when not Ready.</summary>
        RuntimeView? ViewOf(string platform);

        /// <summary>
        /// Loads context and snapshot for the platform once (in parallel) and returns the view; later calls return
        /// the same view with no API call. Concurrent callers share one load. Null when the load failed (see ErrorOf).
        /// </summary>
        Task<RuntimeView?> EnsureLoadedAsync(string platform, CancellationToken cancellationToken = default);

        /// <summary>Forget everything (sign-in, sign-out, session end). The next EnsureLoadedAsync loads again.</summary>
        void Reset();

        /// <summary>Raised when a platform's status changes (Loading, Ready, Failed, reset).</summary>
        event Action? Changed;
    }

    /// <summary>Why a runtime load failed. ProblemTitle/ProblemDetail are the API's error text, for logs and matching only.</summary>
    public sealed record RuntimeLoadError(ProductApiStatus Status, string Message, int? StatusCode,
        string? ProblemTitle = null, string? ProblemDetail = null)
    {
        public RuntimeFailureKind Kind => RuntimeFailure.Classify(this);

        internal static RuntimeLoadError From<T>(ProductApiResult<T> result, string fallback)
            => new(result.Status, result.Message ?? fallback, result.StatusCode, result.Problem?.Title, result.Problem?.Detail);
    }

    /// <summary>
    /// One per circuit (scoped). The single source of runtime metadata for menus and pages: after sign-in it loads
    /// the user's runtime context and the active snapshot once, builds the indexes, and serves every page visit
    /// from memory. Reset on sign-out and when the session ends.
    /// </summary>
    public sealed class RuntimeSession : IRuntimeSession, IDisposable
    {
        private readonly IProductApiClient _api;
        private readonly ISignOutService _signOut;
        private readonly ISessionTokenRefresher _refresher;
        private readonly ILogger<RuntimeSession> _logger;
        private readonly object _lock = new();
        private readonly Dictionary<string, Task<RuntimeView?>> _loads = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, RuntimeView> _views = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, RuntimeLoadError> _errors = new(StringComparer.OrdinalIgnoreCase);
        private int _generation;

        private readonly IProductContext _product;
        private readonly IRuntimeSnapshotCache _cache;

        public RuntimeSession(IProductApiClient api, IProductContext product, IRuntimeSnapshotCache cache,
            ISignOutService signOut, ISessionTokenRefresher refresher, ILogger<RuntimeSession> logger)
        {
            _api = api;
            _product = product;
            _cache = cache;
            _signOut = signOut;
            _refresher = refresher;
            _logger = logger;
            _signOut.SignedOut += OnSessionEndedAsync;
            _refresher.SessionExpired += OnSessionEndedAsync;
        }

        public event Action? Changed;

        public RuntimeSessionStatus StatusOf(string platform)
        {
            lock (_lock)
            {
                if (_views.ContainsKey(platform)) return RuntimeSessionStatus.Ready;
                if (_errors.ContainsKey(platform)) return RuntimeSessionStatus.Failed;
                return _loads.ContainsKey(platform) ? RuntimeSessionStatus.Loading : RuntimeSessionStatus.NotLoaded;
            }
        }

        public RuntimeLoadError? ErrorOf(string platform)
        {
            lock (_lock) return _errors.TryGetValue(platform, out var e) ? e : null;
        }

        public RuntimeView? ViewOf(string platform)
        {
            lock (_lock) return _views.TryGetValue(platform, out var v) ? v : null;
        }

        public Task<RuntimeView?> EnsureLoadedAsync(string platform, CancellationToken cancellationToken = default)
        {
            Task<RuntimeView?> load;
            lock (_lock)
            {
                if (_views.TryGetValue(platform, out var ready)) return Task.FromResult<RuntimeView?>(ready);
                if (!_loads.TryGetValue(platform, out load!))
                {
                    _errors.Remove(platform);
                    load = LoadAsync(platform, _generation);
                    _loads[platform] = load;
                }
            }
            Changed?.Invoke();
            return load.WaitAsync(cancellationToken);
        }

        private async Task<RuntimeView?> LoadAsync(string platform, int generation)
        {
            var watch = Stopwatch.StartNew();
            var (org, product) = ((long)_product.OrganizationId, (long)_product.ProductId);
            var contextTask = _api.GetAsync<ApplicationRuntimeContextDto>(
                _api.WithProduct($"api/product/runtime/context?platform={Uri.EscapeDataString(platform)}"));

            // The context is the user's own (and proves the sign-in is still valid), so it is always fetched.
            // The snapshot is shared and immutable: when one is cached, fetch it only if the context names a newer one;
            // with nothing cached, fetch both in parallel.
            Task<ProductApiResult<ApplicationContextSnapshotDto>>? snapshotTask = null;
            if (_cache.Get(org, product) == null)
                snapshotTask = FetchSnapshotAsync();
            var context = await contextTask;

            var fromCache = false;
            ProductApiResult<ApplicationContextSnapshotDto> snapshot;
            if (snapshotTask != null)
                snapshot = await snapshotTask;
            else if (context.Succeeded && _cache.Get(org, product, context.Value?.SnapshotId) is { } cached)
            {
                snapshot = new(ProductApiStatus.Ok, cached);
                fromCache = true;
            }
            else if (context.Succeeded)
                snapshot = await FetchSnapshotAsync();
            else
                snapshot = new(context.Status, null, context.StatusCode);

            if (!fromCache && snapshot.Succeeded && snapshot.Value != null)
            {
                if (context.Succeeded && context.Value != null && !string.Equals(snapshot.Value.SnapshotId, context.Value.SnapshotId, StringComparison.OrdinalIgnoreCase))
                    _logger.LogWarning("Runtime context names snapshot {ContextSnapshot} but the active snapshot is {ActiveSnapshot}.",
                        context.Value.SnapshotId, snapshot.Value.SnapshotId);
                _cache.Set(org, product, snapshot.Value);
            }

            RuntimeView? view = null;
            RuntimeLoadError? error = null;
            if (!context.Succeeded || context.Value == null)
                error = RuntimeLoadError.From(context, "The app's settings couldn't be loaded.");
            else if (!snapshot.Succeeded || snapshot.Value == null)
                error = RuntimeLoadError.From(snapshot, "The app's pages couldn't be loaded.");
            else
                view = new RuntimeView(platform, context.Value, snapshot.Value);

            lock (_lock)
            {
                if (generation != _generation) return null; // reset while loading: drop the result
                _loads.Remove(platform);
                if (view != null) _views[platform] = view;
                else _errors[platform] = error!;
            }

            if (view != null)
                _logger.LogInformation("Runtime session ready for {Platform}: snapshot {SnapshotId} ({Source}), {Pages} pages, {Menu} menu items, roles {Roles}, landing {Landing} ({LandingSource}), in {Ms} ms.",
                    platform, view.SnapshotId, fromCache ? "cached" : "fetched", view.Snapshot.Features.Sum(f => f.Pages.Count), view.Navigation.Count,
                    string.Join(",", view.RoleKeys), view.LandingRoute ?? "-", view.LandingSource, watch.ElapsedMilliseconds);
            else if (error!.Status == ProductApiStatus.Unauthorized)
                _logger.LogInformation("Runtime session for {Platform} not loaded: nobody is signed in.", platform);
            else if (error.Kind == RuntimeFailureKind.NoAccess)
                _logger.LogInformation("Runtime session for {Platform}: the user has no page here ({Status} {Code} {Problem}).",
                    platform, error.Status, error.StatusCode, error.ProblemTitle);
            else
                _logger.LogWarning("Runtime session for {Platform} failed ({Kind}): {Status} {Code} {Problem} {Detail}",
                    platform, error.Kind, error.Status, error.StatusCode, error.ProblemTitle, error.ProblemDetail);

            Changed?.Invoke();
            return view;
        }

        private Task<ProductApiResult<ApplicationContextSnapshotDto>> FetchSnapshotAsync()
            => _api.GetAsync<ApplicationContextSnapshotDto>(_api.WithProduct("api/product/runtime/snapshot/active"));

        public void Reset()
        {
            lock (_lock)
            {
                _generation++;
                _loads.Clear();
                _views.Clear();
                _errors.Clear();
            }
            Changed?.Invoke();
        }

        private Task OnSessionEndedAsync()
        {
            Reset();
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _signOut.SignedOut -= OnSessionEndedAsync;
            _refresher.SessionExpired -= OnSessionEndedAsync;
        }
    }
}
