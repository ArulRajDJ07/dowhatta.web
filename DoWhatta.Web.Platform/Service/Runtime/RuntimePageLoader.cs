using System.Text.Json;
using DoWhatta.Web.Platform.Service.ProductApi;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// The result of opening an /app address; one of: a page to draw, an error to show in place, an address to go to
    /// instead, or Pending (prerendering, where the stored sign-in can't be read yet: keep showing "Loading").
    /// </summary>
    public sealed record RuntimePageLoad(HiggsDynamicPageModel? Page = null, string? Error = null, string? RedirectTo = null, string? Notice = null,
        bool Forbidden = false)
    {
        /// <summary>The page exists but the user's roles or permissions don't open it (403).</summary>
        public static RuntimePageLoad NoAccess() => new(Error: "Your role doesn't give you access to this page.", Forbidden: true);

        public static readonly RuntimePageLoad Pending = new();
        public bool IsPending => Page == null && Error == null && RedirectTo == null;
    }

    public interface IRuntimePageLoader
    {
        /// <summary>Opens a route, or the user's landing page when it is empty, and loads its sections' data.</summary>
        /// <param name="currentPath">The address being opened ("/app/tasks"), to come back to after signing in.</param>
        Task<RuntimePageLoad> LoadAsync(string? route, string platform, bool isInteractive, string? currentPath);
    }

    /// <summary>Opens published snapshot pages for every product; the product's page only draws the result.</summary>
    public sealed class RuntimePageLoader : IRuntimePageLoader
    {
        private readonly IProductApiClient _api;
        private readonly IRuntimeSession _session;
        private readonly IPublicRuntime _public;

        public RuntimePageLoader(IProductApiClient api, IRuntimeSession session, IPublicRuntime publicRuntime)
        {
            _api = api;
            _session = session;
            _public = publicRuntime;
        }

        public async Task<RuntimePageLoad> LoadAsync(string? route, string platform, bool isInteractive, string? currentPath)
        {
            if (!_api.IsConfigured)
                return new(Error: "The runtime API address isn't configured (DoWhattaRuntime:ProductApiBaseUrl).");

            var view = await _session.EnsureLoadedAsync(platform);
            if (view == null)
            {
                if (!isInteractive) return RuntimePageLoad.Pending;
                if (_session.ErrorOf(platform) is not { } failure)
                    return new(Error: "Couldn't load the app. Please try again.");

                // Not signed in: pages with no role (sign-up, onboarding) open from the public snapshot.
                if (failure.Kind == RuntimeFailureKind.SignedOut && await _public.GetAsync(platform) is { } pub && pub.FindOpenPage(route) is { } open)
                    return new(RuntimePageBuilder.Build(open, pub.Snapshot.Version, platform, canEdit: pub.Can(open, RuntimeAccess.Edit)));
                return new(RedirectTo: RuntimeFailure.PathFor(failure.Kind, currentPath));
            }

            // A newly published snapshot (or changed roles) is picked up on page visits, at most every couple of minutes.
            string? notice = null;
            if (isInteractive && await _session.CheckForUpdateAsync(platform) is { } change)
            {
                view = _session.ViewOf(platform) ?? view;
                if (change.SnapshotChanged)
                    notice = $"The app was updated{(string.IsNullOrWhiteSpace(change.NewVersion) ? "" : $" to v{change.NewVersion}")}.";
            }

            var version = view.Snapshot.Version ?? view.Context.SnapshotVersion;
            var target = RuntimeRoutes.Normalize(route) ?? view.LandingRoute;
            if (target == null) return new(RedirectTo: "/no-access"); // signed in, but no page on this platform
            if (view.FindPage(target) is not { } match)
                return new(Error: $"Page '{target}' isn't in the published snapshot (v{version}).");
            if (!view.CanOpen(match))
                return RuntimePageLoad.NoAccess();

            var canEdit = view.Can(match, RuntimeAccess.Edit);
            return new(RuntimePageBuilder.Build(match, version, platform, await LoadDataAsync(match), canEdit), Notice: notice);
        }

        /// <summary>Each section's OnLoad data, by section id. Sections that name the same address share one call.</summary>
        private async Task<Dictionary<long, RuntimeSectionData>> LoadDataAsync(RuntimePageRef match)
        {
            var calls = RuntimePageBuilder.Sections(match.Page)
                .Select(s => (s.SectionId, Call: RuntimePageBuilder.OnLoadCall(s.WorkflowJson)))
                .Where(x => x.Call != null).ToList();
            var urls = calls.Select(x => x.Call!.Url).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var bodies = await Task.WhenAll(urls.Select(GetAsync));
            var byUrl = urls.Zip(bodies).ToDictionary(x => x.First, x => x.Second, StringComparer.OrdinalIgnoreCase);

            var data = new Dictionary<long, RuntimeSectionData>();
            foreach (var (sectionId, call) in calls)
            {
                var node = byUrl[call!.Url];
                if (node is { } body && !string.IsNullOrWhiteSpace(call.ResultPath))
                    node = RuntimePageBuilder.Lookup(body, call.ResultPath);
                var expected = call.IsList ? JsonValueKind.Array : JsonValueKind.Object;
                data[sectionId] = new RuntimeSectionData(call.IsList, node?.ValueKind == expected ? node : null);
            }
            return data;
        }

        private async Task<JsonElement?> GetAsync(string url)
        {
            if (url.Contains("://") || url.StartsWith("//")) return null; // only Product API paths
            var result = await _api.GetAsync<JsonElement>(_api.WithProduct(url.TrimStart('/')));
            return result.Succeeded ? result.Value : null;
        }
    }
}
