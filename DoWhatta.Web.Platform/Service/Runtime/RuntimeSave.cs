using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Product;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// How a page saves, from its metadata: the page's saveConfigJson (or its one section that has one) and the
    /// OnSave steps and routeRules of its workflowJson. For example
    /// <code>{"mode":"internal","url":"/api/product/partnertask","httpMethod":"POST","payloadSource":"page","payloadMap":{"phoneNumber":"PhoneNumber"},"successMessage":"Task added"}</code>
    /// </summary>
    public sealed class RuntimeSavePlan
    {
        public string? Url { get; private init; }
        public string Method { get; private init; } = "POST";
        /// <summary>"internal" (the Product API, the default) or "external" (another API, named by <see cref="Api"/>).</summary>
        public string Mode { get; private init; } = "internal";
        public string? Api { get; private init; }
        /// <summary>Payload key → source: a field name ("PhoneNumber") or a template ("{{Session.PhoneNumber}}"). Empty sends every shown field.</summary>
        public IReadOnlyList<KeyValuePair<string, string>> PayloadMap { get; private init; } = Array.Empty<KeyValuePair<string, string>>();
        public string? SuccessMessage { get; private init; }
        /// <summary>The OnSave steps in order (validatePage, save, setValue, evaluateRouting, ...); validatePage then save when none are given.</summary>
        public IReadOnlyList<JsonElement> Steps { get; private init; } = Array.Empty<JsonElement>();
        /// <summary>Where to go after saving, for evaluateRouting (7.6).</summary>
        public IReadOnlyList<JsonElement> RouteRules { get; private init; } = Array.Empty<JsonElement>();

        public bool CanSend => !string.IsNullOrWhiteSpace(Url);

        public static string StepName(JsonElement step) => step.ValueKind == JsonValueKind.Object && step.TryGetProperty("action", out var a) && a.ValueKind == JsonValueKind.String ? a.GetString()! : "";

        /// <summary>The plan for a page; null when it has neither a save config nor OnSave steps.</summary>
        public static RuntimeSavePlan? For(PageDto page)
        {
            var saveJson = page.SaveConfigJson;
            if (string.IsNullOrWhiteSpace(saveJson))
            {
                var withConfig = page.Sections.Where(s => !string.IsNullOrWhiteSpace(s.SaveConfigJson)).ToList();
                if (withConfig.Count == 1) saveJson = withConfig[0].SaveConfigJson;
            }
            var save = Parse(saveJson);
            var flow = Parse(page.WorkflowJson);
            var steps = flow is { } f && f.TryGetProperty("events", out var ev) && ev.ValueKind == JsonValueKind.Object
                        && TryGet(ev, "OnSave") is { ValueKind: JsonValueKind.Array } onSave
                ? onSave.EnumerateArray().Where(s => s.ValueKind == JsonValueKind.Object).Select(RuntimeWorkflowSteps.Flatten).ToList()
                : new List<JsonElement>();
            if (save == null && steps.Count == 0) return null;

            var map = new List<KeyValuePair<string, string>>();
            if (save is { } sm && TryGet(sm, "payloadMap") is { ValueKind: JsonValueKind.Object } pm)
                foreach (var p in pm.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.String) map.Add(new(p.Name, p.Value.GetString()!));

            return new RuntimeSavePlan
            {
                Url = Str(save, "url"),
                Method = (Str(save, "httpMethod") ?? Str(save, "method") ?? "POST").ToUpperInvariant(),
                Mode = Str(save, "mode") ?? "internal",
                Api = Str(save, "api"),
                PayloadMap = map,
                SuccessMessage = Str(save, "successMessage"),
                Steps = steps.Count > 0 ? steps : Defaults,
                RouteRules = flow is { } fl && TryGet(fl, "routeRules") is { ValueKind: JsonValueKind.Array } rr
                    ? rr.EnumerateArray().Select(r => r.Clone()).ToList() : new List<JsonElement>(),
            };
        }

        private static readonly IReadOnlyList<JsonElement> Defaults = new[]
        {
            JsonDocument.Parse("""{"action":"validatePage"}""").RootElement.Clone(),
            JsonDocument.Parse("""{"action":"save"}""").RootElement.Clone(),
        };

        private static JsonElement? Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                using var doc = JsonDocument.Parse(json);
                return doc.RootElement.ValueKind == JsonValueKind.Object ? doc.RootElement.Clone() : null;
            }
            catch (JsonException) { return null; }
        }

        private static JsonElement? TryGet(JsonElement o, string name)
        {
            foreach (var p in o.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p.Value;
            return null;
        }

        private static string? Str(JsonElement? o, string name)
            => o is { } e && TryGet(e, name) is { ValueKind: JsonValueKind.String } v && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString()!.Trim() : null;
    }

    /// <summary>What a save did: whether it was stored, a message for the page, and the server's reply ({{Result.x}}).</summary>
    public sealed record RuntimeSaveOutcome(bool Saved, string? Notice, JsonElement? Result = null)
    {
        /// <summary>OnSave steps this version doesn't run yet (reloadRuntimeContext, ...), from the first such step on.</summary>
        public IReadOnlyList<JsonElement> Remaining { get; init; } = Array.Empty<JsonElement>();

        /// <summary>The runtime route to open next ("tasks", "" for the landing page), from evaluateRouting; null to stay.</summary>
        public string? NavigateTo { get; init; }

        /// <summary>Replace the current page in the browser history, so Back doesn't return to the saved form.</summary>
        public bool Replace { get; init; }
    }

    public interface IRuntimePageSaver
    {
        /// <summary>Runs the page's OnSave steps: validatePage marks fields, save sends the page and maps the server's field errors.</summary>
        Task<RuntimeSaveOutcome> SaveAsync(HiggsDynamicPageModel page, RuntimeSavePlan? plan, RuntimeTemplateValues values, CancellationToken cancellationToken = default);
    }

    public sealed class RuntimePageSaver : IRuntimePageSaver
    {
        private readonly IProductApiClient _api;
        private readonly IProductContext _product;
        private readonly IRuntimeSessionValues _session;
        private readonly IRuntimePlatformApi? _platformApi;
        private readonly IRuntimeSignIn? _signIn;
        private readonly IRuntimeSession? _runtime;

        public RuntimePageSaver(IProductApiClient api, IProductContext product, IRuntimeSessionValues? session = null,
            IRuntimePlatformApi? platformApi = null, IRuntimeSignIn? signIn = null, IRuntimeSession? runtime = null)
        {
            _api = api;
            _product = product;
            _session = session ?? new RuntimeSessionValues();
            _platformApi = platformApi;
            _signIn = signIn;
            _runtime = runtime;
        }

        public async Task<RuntimeSaveOutcome> SaveAsync(HiggsDynamicPageModel page, RuntimeSavePlan? plan, RuntimeTemplateValues values, CancellationToken cancellationToken = default)
        {
            page.ClearErrors();
            if (plan == null)
                return Check(page) ?? new RuntimeSaveOutcome(false, "Saving isn't set up for this page yet.");

            JsonElement? result = null;
            var saved = false;
            string? navigateTo = null;
            var replace = false;
            string? message = null;
            for (var i = 0; i < plan.Steps.Count; i++)
            {
                var step = plan.Steps[i];
                switch (RuntimeSavePlan.StepName(step).ToLowerInvariant())
                {
                    case "validatepage":
                        if (Check(page) is { } invalid) return invalid;
                        break;
                    case "save":
                        if (!plan.CanSend) return new RuntimeSaveOutcome(false, "Saving isn't set up for this page yet.");
                        var external = !string.Equals(plan.Mode, "internal", StringComparison.OrdinalIgnoreCase);
                        if (external && (!string.Equals(plan.Api, "platform", StringComparison.OrdinalIgnoreCase) || _platformApi == null))
                            return new RuntimeSaveOutcome(false, $"This page saves to the {plan.Api ?? "external"} API, which the app can't reach yet.");
                        var sent = await SendAsync(page, plan, values, external, cancellationToken);
                        if (!sent.Saved) return sent;
                        result = sent.Result;
                        saved = true;
                        break;
                    case "setvalue":
                        SetValue(step, Scopes(page, values, _product, result, _session.All));
                        break;
                    case "reloadruntimecontext":
                        // After onboarding's OTP verify: sign in with the token pair setValue kept, then load the signed-in
                        // app so {{Runtime.landingRoute}} is the new user's home page.
                        if (await SignInAndReloadAsync(values) is not { } reloaded)
                            return Done(page, plan, saved, result) with { Notice = "You're verified, but we couldn't sign you in. Please sign in from the login page." };
                        values = reloaded;
                        break;
                    case "evaluaterouting":
                        if (Route(plan.RouteRules, Scopes(page, values, _product, result, _session.All)) is { } next)
                        {
                            navigateTo = next.Route;
                            replace = next.Replace;
                        }
                        break;
                    case "navigate":
                        // {"action":"navigate","route":"tasks/{{Result.id}}","replace":true}: like a route rule that always holds.
                        if (Route(new[] { step }, Scopes(page, values, _product, result, _session.All)) is { } go)
                        {
                            navigateTo = go.Route;
                            replace = go.Replace;
                        }
                        break;
                    case "showmessage":
                        // {"action":"showMessage","value":"Task {{Result.title}} added"}: the notice the page shows.
                        if ((Str(step, "value") ?? Str(step, "message")) is { } text)
                            message = RuleEvaluator.Fill(text, Scopes(page, values, _product, result, _session.All));
                        break;
                    default:
                        // Not run yet (reloadRuntimeContext and the like, 7.7): stop here and say what's left.
                        return Done(page, plan, saved, result, message) with { Remaining = plan.Steps.Skip(i).ToList(), NavigateTo = navigateTo, Replace = replace };
                }
            }
            // Moving on after the steps ran (e.g. onboarding/role keeps its choice in Session): nothing is left unsaved,
            // so leaving must not ask "discard your changes?".
            if (navigateTo != null) page.MarkClean();
            return Done(page, plan, saved, result, message) with { NavigateTo = navigateTo, Replace = replace };
        }

        private async Task<RuntimeTemplateValues?> SignInAndReloadAsync(RuntimeTemplateValues values)
        {
            var session = _session.All;
            var token = session.TryGetValue("Token", out var t) ? t : null;
            if (!string.IsNullOrWhiteSpace(token))
            {
                if (_signIn == null) return null;
                var refresh = session.TryGetValue("RefreshToken", out var r) ? r : null;
                var ok = await _signIn.SignInAsync(token, refresh, session.TryGetValue("PhoneNumber", out var p) ? p : null);
                // The tokens now live where every other sign-in keeps them; flow values don't hold on to them.
                _session.Remove("Token");
                _session.Remove("RefreshToken");
                if (!ok) return null;
            }
            if (_runtime == null) return values;
            _runtime.Reset();
            var view = await _runtime.EnsureLoadedAsync(values.Platform ?? "Mobile");
            return view == null ? null : values with { LandingRoute = view.LandingRoute, UserId = view.Context.UserContext.UserId };
        }

        // {"action":"setValue","target":"Session.PhoneNumber","value":"{{Fields.PhoneNumber}}"}: only Session values are kept.
        private void SetValue(JsonElement step, Dictionary<string, object?> scopes)
        {
            var target = Str(step, "target");
            if (target == null) return;
            var dot = target.IndexOf('.');
            if (dot < 0 || !target[..dot].Equals("Session", StringComparison.OrdinalIgnoreCase)) return;
            var raw = step.TryGetProperty("value", out var v) ? v : default;
            var value = raw.ValueKind switch
            {
                JsonValueKind.String => RuleEvaluator.Fill(raw.GetString(), scopes),
                JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => raw.GetRawText(),
                _ => null,
            };
            _session.Set(target[(dot + 1)..], value);
        }

        /// <summary>
        /// The first route rule that holds: {"when":"{{Result.isNewUser}} == true","route":"onboarding/profile","replace":true}.
        /// No "when" holds always. The route is filled in ("{{Runtime.landingRoute}}"); a rule whose route names a value
        /// that is missing (it would open the wrong page) or that points off the app is skipped.
        /// </summary>
        public static (string Route, bool Replace)? Route(IReadOnlyList<JsonElement> rules, IDictionary<string, object?> scopes)
        {
            foreach (var rule in rules)
            {
                if (rule.ValueKind != JsonValueKind.Object) continue;
                if (!RuleEvaluator.TryEvaluate(Str(rule, "when"), scopes, out var holds, out _) || !holds) continue;
                var template = Str(rule, "route") ?? "";
                if (System.Text.RegularExpressions.Regex.Matches(template, @"\{\{(.*?)\}\}")
                    .Any(m => RuleEvaluator.Resolve(m.Groups[1].Value.Trim(), scopes) is null or "")) continue;
                var route = RuleEvaluator.Fill(template, scopes).Trim();
                if (route.Contains("://") || route.StartsWith("//") || route.Contains("{{")) continue;
                var replace = rule.TryGetProperty("replace", out var r) && r.ValueKind == JsonValueKind.True;
                return (route.Trim('/'), replace);
            }
            return null;
        }

        private static string? Str(JsonElement o, string name)
        {
            foreach (var p in o.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.String)
                    return string.IsNullOrWhiteSpace(p.Value.GetString()) ? null : p.Value.GetString();
            return null;
        }

        /// <summary>Everything a rule or template after a save can read: Fields, Result, Session, Runtime, Route, Query, User, Product.</summary>
        private static Dictionary<string, object?> Scopes(HiggsDynamicPageModel page, RuntimeTemplateValues values, IProductContext? product,
            JsonElement? result, IReadOnlyDictionary<string, string?> session)
        {
            var scopes = Scopes(new Dictionary<string, object?>(RuntimeFormValues.Read(page).Values, StringComparer.OrdinalIgnoreCase), values, product);
            scopes["Result"] = result;
            scopes["Session"] = session.ToDictionary(kv => kv.Key, kv => (object?)kv.Value, StringComparer.OrdinalIgnoreCase);
            return scopes;
        }

        private static RuntimeSaveOutcome Done(HiggsDynamicPageModel page, RuntimeSavePlan plan, bool saved, JsonElement? result, string? message = null)
        {
            if (saved) page.MarkClean();
            return new RuntimeSaveOutcome(saved, message ?? (saved ? plan.SuccessMessage ?? "Saved." : null), result);
        }

        // Marks each problem field; null when the page is fine.
        private static RuntimeSaveOutcome? Check(HiggsDynamicPageModel page)
        {
            var errors = RuntimeValidation.Check(page);
            foreach (var (field, message) in errors) field.ErrorMessage = message;
            return errors.Count switch
            {
                0 => null,
                1 => new RuntimeSaveOutcome(false, "Please fix the field marked below."),
                var n => new RuntimeSaveOutcome(false, $"Please fix the {n} fields marked below."),
            };
        }

        private async Task<RuntimeSaveOutcome> SendAsync(HiggsDynamicPageModel page, RuntimeSavePlan plan, RuntimeTemplateValues values, bool external, CancellationToken ct)
        {
            var url = RuntimeUrlTemplate.Resolve(plan.Url!, values, out var missing);
            if (url == null || url.Contains("://") || url.StartsWith("//"))
                return new RuntimeSaveOutcome(false, missing != null ? $"This page can't be saved: {missing} is missing from the address." : "Saving isn't set up correctly for this page.");

            var payload = Payload(page, plan, values, _product, _session.All);
            var method = new HttpMethod(plan.Method);
            var response = external
                ? await _platformApi!.SendAsync(method, url, payload, ct)
                : await _api.SendAsync<JsonElement>(method, _api.WithProduct(url.TrimStart('/')), payload, ct);
            if (response.Succeeded) return new RuntimeSaveOutcome(true, null, response.Value.ValueKind == JsonValueKind.Undefined ? null : response.Value);

            var matched = RuntimeValidation.FromServer(page, response.Problem?.Errors, out var unmatched);
            foreach (var (field, message) in matched) field.ErrorMessage = message;
            var notice = unmatched.Count > 0 ? string.Join(" ", unmatched)
                : matched.Count > 0 ? (matched.Count == 1 ? "Please fix the field marked below." : $"Please fix the {matched.Count} fields marked below.")
                : response.Message ?? "Saving didn't work. Please try again.";
            return new RuntimeSaveOutcome(false, notice);
        }

        /// <summary>
        /// The body to send: every shown field by entityFieldName, typed (RuntimeFormValues); or, with a payloadMap, just
        /// its keys. A map source is a field name ("PhoneNumber", the v5 onboarding pages) or a template: a source that is
        /// only "{{Fields.X}}" keeps the value's type, others are filled in as text from Fields, Route, Query, User and Product.
        /// </summary>
        public static Dictionary<string, object?> Payload(HiggsDynamicPageModel page, RuntimeSavePlan plan, RuntimeTemplateValues values, IProductContext? product = null,
            IReadOnlyDictionary<string, string?>? session = null)
        {
            var fields = RuntimeFormValues.Read(page).Values;
            if (plan.PayloadMap.Count == 0) return new Dictionary<string, object?>(fields, StringComparer.OrdinalIgnoreCase);

            var byName = new Dictionary<string, object?>(fields, StringComparer.OrdinalIgnoreCase);
            foreach (var f in page.ShownEditableFields)   // a map may also name a field by its label-like name
                if (!string.IsNullOrWhiteSpace(f.FieldName) && !byName.ContainsKey(f.FieldName)
                    && fields.TryGetValue(string.IsNullOrWhiteSpace(f.EntityFieldName) ? f.FieldName : f.EntityFieldName, out var v))
                    byName[f.FieldName] = v;

            var scopes = Scopes(byName, values, product);
            scopes["Session"] = (session ?? new Dictionary<string, string?>()).ToDictionary(kv => kv.Key, kv => (object?)kv.Value, StringComparer.OrdinalIgnoreCase);
            var body = new Dictionary<string, object?>();
            foreach (var (key, source) in plan.PayloadMap)
            {
                var s = source.Trim();
                if (!s.Contains("{{")) { body[key] = byName.TryGetValue(s, out var v) ? v : null; continue; }
                if (s.StartsWith("{{") && s.EndsWith("}}") && s.IndexOf("{{", 2, StringComparison.Ordinal) < 0)
                {
                    var path = s[2..^2].Trim();
                    body[key] = path.StartsWith("Fields.", StringComparison.OrdinalIgnoreCase) && byName.TryGetValue(path[7..], out var typed)
                        ? typed : RuleEvaluator.Resolve(path, scopes);
                    continue;
                }
                body[key] = RuleEvaluator.Fill(s, scopes);
            }
            return body;
        }

        private static Dictionary<string, object?> Scopes(Dictionary<string, object?> fields, RuntimeTemplateValues values, IProductContext? product)
        {
            var query = values.Query.ToDictionary(kv => kv.Key, kv => (object?)kv.Value, StringComparer.OrdinalIgnoreCase);
            var route = new Dictionary<string, object?>(query, StringComparer.OrdinalIgnoreCase);
            foreach (var kv in values.Route) route[kv.Key] = kv.Value;
            return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Fields"] = fields.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase),
                ["Route"] = route,
                ["Query"] = query,
                ["User"] = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["id"] = values.UserId },
                ["Runtime"] = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["landingRoute"] = values.LandingRoute ?? "" },
                ["Product"] = product == null ? null : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["ProductId"] = product.ProductId, ["OrganizationId"] = product.OrganizationId, ["ProductCode"] = product.ProductCode,
                },
            };
        }
    }
}
