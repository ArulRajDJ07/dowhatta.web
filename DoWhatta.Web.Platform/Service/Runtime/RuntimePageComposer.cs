using System.Text.Json;
using Higgs.Blazor.Common;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Services;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    public interface IRuntimePageComposer
    {
        /// <summary>
        /// Builds the page for a route (or the user's landing page when route is empty) from the published
        /// snapshot, binds its OnLoad data, and publishes the user's role-based menu to HiggsNavigationState.
        /// </summary>
        Task<RuntimePageResult> ComposeAsync(string? route, string platform);

        /// <summary>Loads the user's menu into HiggsNavigationState if it isn't there yet (for non-runtime pages).</summary>
        Task EnsureMenuAsync(string platform);
    }

    public sealed record RuntimePageResult(HiggsDynamicPageModel Page, string? Route);

    /// <summary>Product-neutral: works for any product whose snapshot the Product API serves.</summary>
    public class RuntimePageComposer : IRuntimePageComposer
    {
        private readonly IRuntimeService _runtime;
        private readonly HiggsNavigationState _nav;
        private readonly IDoWhattaContextService _appContext;

        public RuntimePageComposer(IRuntimeService runtime, HiggsNavigationState nav, IDoWhattaContextService appContext)
        {
            _runtime = runtime;
            _nav = nav;
            _appContext = appContext;
        }

        public async Task<RuntimePageResult> ComposeAsync(string? route, string platform)
        {
            if (!_runtime.IsConfigured)
                return Fail("The runtime API address isn't configured (DoWhattaRuntime:ProductApiBaseUrl).");

            await _appContext.InitializeAsync();
            if (string.IsNullOrWhiteSpace(_appContext.Current?.Token))
                return Fail("Please sign in to continue.");

            var context = await _runtime.GetContextAsync(platform);
            var snapshot = await _runtime.GetSnapshotAsync();
            if (context == null || snapshot == null)
                return Fail("Couldn't load the app from the runtime API. Please sign in again.");

            var version = snapshot.Version ?? context.SnapshotVersion;
            var target = RuntimeService.Normalize(route) ?? await _runtime.GetLandingRouteAsync(platform);
            var match = target == null ? null : await _runtime.FindPageAsync(target);

            _nav.Set(RuntimeHiggsMapper.ToNavGroups(context, snapshot, platform), target == null ? null : RuntimeHiggsMapper.Href(target, platform));

            if (match == null)
                return Fail($"Page '{target}' isn't in the published snapshot (v{version}).", target);

            var roles = context.UserContext?.RoleKeys ?? new();
            var pageRoles = match.Page.AllowedRoles ?? new();
            if (pageRoles.Count > 0 && !roles.Any(r => pageRoles.Contains(r, StringComparer.OrdinalIgnoreCase)))
                return new RuntimePageResult(new HiggsDynamicPageModel { Title = match.Page.Name ?? "", Error = "Your role can't open this page." }, target);

            var data = await LoadSectionDataAsync(match.Page);
            return new RuntimePageResult(RuntimeHiggsMapper.ToPageModel(match, version, data, platform), target);
        }

        public async Task EnsureMenuAsync(string platform)
        {
            if (_nav.HasMenu || !_runtime.IsConfigured) return;
            await _appContext.InitializeAsync();
            if (string.IsNullOrWhiteSpace(_appContext.Current?.Token)) return;
            var context = await _runtime.GetContextAsync(platform);
            if (context == null) return;
            var snapshot = await _runtime.GetSnapshotAsync();
            _nav.Set(RuntimeHiggsMapper.ToNavGroups(context, snapshot, platform));
        }

        private async Task<Dictionary<int, JsonElement?>> LoadSectionDataAsync(RuntimePage page)
        {
            var data = new Dictionary<int, JsonElement?>();
            var responses = new Dictionary<string, JsonElement?>(StringComparer.OrdinalIgnoreCase);
            foreach (var section in page.Sections.Where(s => s.IsVisible))
            {
                var call = RuntimeHiggsMapper.OnLoadCall(section.WorkflowJson);
                if (call == null) continue;
                if (!responses.TryGetValue(call.Value.Url, out var body))
                    responses[call.Value.Url] = body = await _runtime.GetDataAsync(call.Value.Url);

                var node = body;
                if (node.HasValue && !string.IsNullOrWhiteSpace(call.Value.ResultPath))
                    node = RuntimeHiggsMapper.Lookup(node.Value, call.Value.ResultPath);

                var wantList = string.Equals(call.Value.BindAs, "list", StringComparison.OrdinalIgnoreCase);
                // A list section whose call failed still shows as an (empty) list.
                data[section.SectionId] = wantList
                    ? (node is { ValueKind: JsonValueKind.Array } ? node : JsonDocument.Parse("[]").RootElement.Clone())
                    : (node is { ValueKind: JsonValueKind.Object } ? node : null);
            }
            return data;
        }

        private static RuntimePageResult Fail(string message, string? route = null)
            => new(new HiggsDynamicPageModel { Error = message }, route);
    }
}
