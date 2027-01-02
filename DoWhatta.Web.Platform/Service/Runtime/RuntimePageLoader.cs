using System.Text.Json;
using DoWhatta.Web.Platform.Service.ProductApi;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// The result of opening an /app address; one of: a page to draw, an error to show in place, an address to go to
    /// instead, or Pending (prerendering, where the stored sign-in can't be read yet: keep showing "Loading").
    /// </summary>
    /// <param name="SignedIn">The visit was signed in, so a failure offers the user's home page, not the sign-in page.</param>
    public sealed record RuntimePageLoad(HiggsDynamicPageModel? Page = null, string? Error = null, string? RedirectTo = null, string? Notice = null,
        bool Forbidden = false, bool SignedIn = false)
    {
        /// <summary>The page exists but the user's roles or permissions don't open it (403).</summary>
        public static RuntimePageLoad NoAccess() => new(Error: "Your role doesn't give you access to this page.", Forbidden: true, SignedIn: true);

        /// <summary>How the page saves (7.5); null when it has no save config.</summary>
        public RuntimeSavePlan? Save { get; init; }

        /// <summary>The address, user and clock values the page was opened with, for templates in the save.</summary>
        public RuntimeTemplateValues? Values { get; init; }

        /// <summary>How the page draws as a full-screen flow step (workflowJson "screen"); null for an ordinary page.</summary>
        public RuntimeScreen? Screen { get; init; }

        /// <summary>What the page does when a field changes (workflowJson events "OnFieldChange_&lt;field&gt;"); null when nothing.</summary>
        public RuntimeFieldChangePlan? FieldChanges { get; init; }

        public static readonly RuntimePageLoad Pending = new();
        public bool IsPending => Page == null && Error == null && RedirectTo == null;
    }

    public interface IRuntimePageLoader
    {
        /// <summary>Opens a route, or the user's landing page when it is empty, and loads its sections' data.</summary>
        /// <param name="currentPath">The address being opened ("/app/tasks?id=7"): to come back to after signing in, and
        /// the source of {{Query.x}} / {{Route.x}} values in OnLoad URLs.</param>
        /// <param name="cancellationToken">Cancelled when the user moves on to another page: its data calls stop.</param>
        Task<RuntimePageLoad> LoadAsync(string? route, string platform, bool isInteractive, string? currentPath, CancellationToken cancellationToken = default);
    }

    /// <summary>How a product signs people in, for the runtime page loader.</summary>
    public sealed class RuntimeSignInOptions
    {
        /// <summary>
        /// True for a product made only of published pages (no sign-in page of its own at "/"): a signed-out visit to
        /// /app opens the public snapshot's landing page (its sign-in or sign-up page) instead of going to "/".
        /// </summary>
        public bool SignInFromPublicPages { get; init; }

        /// <summary>
        /// A sign-in page of the runtime host itself (e.g. "/signin"), for a product made in Studio that has none of its own: a
        /// signed-out visit goes there, and comes back to the page it asked for. Null keeps the behaviour above.
        /// </summary>
        public string? SignInPath { get; init; }
    }

    /// <summary>Opens published snapshot pages for every product; the product's page only draws the result.</summary>
    public sealed class RuntimePageLoader : IRuntimePageLoader
    {
        private readonly IProductApiClient _api;
        private readonly IRuntimeSession _session;
        private readonly IPublicRuntime _public;

        private readonly TimeProvider _time;
        private readonly RuntimeSignInOptions _signIn;
        private readonly IRuntimeSessionValues? _flow;

        public RuntimePageLoader(IProductApiClient api, IRuntimeSession session, IPublicRuntime publicRuntime, TimeProvider? time = null,
            RuntimeSignInOptions? signIn = null, IRuntimeSessionValues? flow = null)
        {
            _flow = flow;
            _signIn = signIn ?? new RuntimeSignInOptions();
            _api = api;
            _session = session;
            _public = publicRuntime;
            _time = time ?? TimeProvider.System;
        }

        public async Task<RuntimePageLoad> LoadAsync(string? route, string platform, bool isInteractive, string? currentPath, CancellationToken cancellationToken = default)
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
                if (failure.Kind == RuntimeFailureKind.SignedOut && await _public.GetAsync(platform) is { } pub
                    && pub.MatchPage(_signIn.SignInFromPublicPages ? RuntimeRoutes.Normalize(route) ?? pub.LandingRoute : route, out var publicRouteValues) is { } open && pub.CanOpen(open))
                {
                    var publicValues = RuntimeTemplateValues.For(currentPath, null, _time.GetUtcNow()) with { Route = publicRouteValues, LandingRoute = pub.LandingRoute, Platform = platform, Session = FlowValues() };
                    var publicScreen = RuntimeScreen.Parse(open.Page.WorkflowJson);
                    var publicPage = RuntimePageBuilder.Build(open, pub.Snapshot.Version, platform, canEdit: pub.Can(open, RuntimeAccess.Edit), values: publicValues);
                    if (publicScreen != null) RestoreFlowChoices(publicPage, publicValues);
                    return new(publicPage)
                    { Save = RuntimeSavePlan.For(open.Page), Values = publicValues, Screen = publicScreen };
                }
                // With no sign-in page at "/", going there would come straight back: say so instead.
                if (!string.IsNullOrWhiteSpace(_signIn.SignInPath) && failure.Kind == RuntimeFailureKind.SignedOut)
                    return new(RedirectTo: $"{_signIn.SignInPath}?returnUrl={Uri.EscapeDataString(string.IsNullOrWhiteSpace(currentPath) ? "/app" : currentPath)}");
                return new(RedirectTo: _signIn.SignInFromPublicPages && failure.Kind == RuntimeFailureKind.SignedOut
                    ? "/app-problem/signedout"
                    : RuntimeFailure.PathFor(failure.Kind, currentPath, platform));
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
            if (target == null) return new(RedirectTo: RuntimeFailure.PathFor(RuntimeFailureKind.NoAccess, platform: platform)); // signed in, but no page on this platform
            if (view.MatchPage(target, out var routeValues) is not { } match)
                return new(Error: $"Page '{target}' isn't in the published snapshot (v{version}).", SignedIn: true);
            if (!view.CanOpen(match))
                return RuntimePageLoad.NoAccess();

            var canEdit = view.Can(match, RuntimeAccess.Edit);
            var values = RuntimeTemplateValues.For(currentPath, view.Context.UserContext.UserId, _time.GetUtcNow()) with { Route = routeValues, LandingRoute = view.LandingRoute, Platform = platform, Session = FlowValues() };
            var data = await LoadDataAsync(match, values, cancellationToken);
            var screen = RuntimeScreen.Parse(match.Page.WorkflowJson);
            var built = RuntimePageBuilder.Build(match, version, platform, data, canEdit, values);
            if (screen != null) RestoreFlowChoices(built, values);
            return new(built, Notice: notice)
            { Save = canEdit ? RuntimeSavePlan.For(match.Page) : null, Values = values, Screen = screen,
              FieldChanges = canEdit ? RuntimeFieldChangePlan.For(match.Page) : null };
        }

        /// <summary>
        /// A step of a sign-up flow reopened with Back shows what the user chose there: a field that is empty takes the
        /// value the flow kept under the field's own name (the step's "setValue" to Session.VehicleType, Session.RoleKey,
        /// Session.PhoneNumber...). Nothing else is filled in, so a code or a password is never brought back.
        /// </summary>
        private static void RestoreFlowChoices(HiggsDynamicPageModel page, RuntimeTemplateValues values)
        {
            if (values.Session.Count == 0) return;
            var changed = false;
            foreach (var field in page.EditableFields)
            {
                if (!string.IsNullOrEmpty(field.Value) || string.IsNullOrWhiteSpace(field.EntityFieldName)) continue;
                if (values.Session.TryGetValue(field.EntityFieldName, out var kept) && !string.IsNullOrEmpty(kept))
                {
                    field.Value = kept;
                    changed = true;
                }
            }
            if (changed) page.MarkClean();
        }

        /// <summary>
        /// Each section's OnLoad data, by section id. Every GET step runs, with {{…}} values filled in from the address,
        /// the user and the clock; the same address is fetched once for the whole page. A step that fails, or names a value
        /// the address doesn't give, marks only its own section, which says so; the rest of the page still opens.
        /// </summary>
        private async Task<Dictionary<long, RuntimeSectionData>> LoadDataAsync(RuntimePageRef match, RuntimeTemplateValues values, CancellationToken cancellationToken)
        {
            var sections = RuntimePageBuilder.Sections(match.Page)
                .Select(s => (s.SectionId, Calls: RuntimePageBuilder.OnLoadCalls(s.WorkflowJson)))
                .Where(x => x.Calls.Count > 0).ToList();

            // Fill in the templates first, so each distinct address is fetched once.
            var resolved = sections.ToDictionary(x => x.SectionId, x => x.Calls.Select(c =>
            {
                var url = RuntimeUrlTemplate.Resolve(c.Url, values, out var missing);
                return (Call: c, Url: url, Missing: missing);
            }).ToList());
            var urls = resolved.Values.SelectMany(v => v).Where(v => v.Url != null).Select(v => v.Url!)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var bodies = await Task.WhenAll(urls.Select(u => GetAsync(u, cancellationToken)));
            cancellationToken.ThrowIfCancellationRequested();
            var byUrl = urls.Zip(bodies).ToDictionary(x => x.First, x => x.Second, StringComparer.OrdinalIgnoreCase);

            var data = new Dictionary<long, RuntimeSectionData>();
            foreach (var (sectionId, steps) in resolved)
            {
                var isList = steps[0].Call.IsList;
                var expected = isList ? JsonValueKind.Array : JsonValueKind.Object;
                string? error = null;
                var parts = new List<JsonElement>();
                foreach (var (call, url, missing) in steps)
                {
                    if (url == null) { error ??= $"This part needs {missing}, which this address doesn't give."; continue; }
                    if (byUrl[url] is not { } body) { error ??= "Couldn't load this part. Please try again."; continue; }
                    var node = string.IsNullOrWhiteSpace(call.ResultPath) ? body : RuntimePageBuilder.Lookup(body, call.ResultPath);
                    if (node?.ValueKind == expected) parts.Add(node.Value);
                }
                data[sectionId] = new RuntimeSectionData(isList, RuntimePageBuilder.Combine(parts, isList), error);
            }
            return data;
        }

        // A copy of the flow's values as the page opens, for render conditions.
        private IReadOnlyDictionary<string, string?> FlowValues()
            => _flow == null ? new Dictionary<string, string?>() : new Dictionary<string, string?>(_flow.All, StringComparer.OrdinalIgnoreCase);

        // The body, or null when the call failed. Only Product API paths are called.
        private async Task<JsonElement?> GetAsync(string url, CancellationToken cancellationToken)
        {
            if (url.Contains("://") || url.StartsWith("//")) return null;
            var result = await _api.GetAsync<JsonElement>(_api.WithProduct(url.TrimStart('/')), cancellationToken);
            return result.Succeeded ? result.Value : null;
        }    }
}
