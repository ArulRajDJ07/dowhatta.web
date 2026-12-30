using System.Net;
using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Models;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>One welcome slide of a "slides" screen. Text is plain; a "\n" breaks the line.</summary>
    public sealed record RuntimeSlide(string? Title, string? Highlight, string? Description, string? Image, string? ButtonText);

    /// <summary>The call a "Resend" link makes again (an OTP screen): the same shape as a page's save config.</summary>
    public sealed record RuntimeResend(int Seconds, string? Api, string Url, string Method, JsonElement? Payload);

    /// <summary>
    /// How a page draws as a full-screen step of a flow (sign-up, onboarding) instead of a form, from the "screen" object
    /// of its workflowJson, for every product:
    /// <code>{"screen":{"kind":"mobile","header":"Registration","title":"Enter Mobile","submitText":"Get OTP","step":1,"steps":6}}</code>
    /// Kinds: slides, choice, mobile, otp, text (one optional line of text, e.g. a name), documents, complete. The page's own fields, save and routeRules still do
    /// the work; the screen only says how it looks. All text is plain (never markup); {{Session.x}} and the like are
    /// filled in when it is drawn.
    /// </summary>
    public sealed class RuntimeScreen
    {
        public string Kind { get; private init; } = "";
        /// <summary>The first page of the sign-up flow: "Register" on the sign-in page opens it.</summary>
        public bool Start { get; private init; }
        /// <summary>The bar at the top, next to the back arrow: one text, or texts by a session value (see <see cref="HeaderFor"/>).</summary>
        public string? Header { get; private init; }
        public IReadOnlyDictionary<string, string> HeaderByRole { get; private init; } = new Dictionary<string, string>();
        public string? Title { get; private init; }
        public string? Description { get; private init; }
        /// <summary>The full-screen picture behind the step: a path under the product's theme.</summary>
        public string? Background { get; private init; }
        public string? Logo { get; private init; }
        public int? Step { get; private init; }
        public int? Steps { get; private init; }
        public string? SubmitText { get; private init; }
        public string? Note { get; private init; }
        public string? CountryCode { get; private init; }
        /// <summary>The number an OTP screen says it sent the code to, e.g. "{{Session.PhoneNumber}}".</summary>
        public string? Phone { get; private init; }
        /// <summary>A choice screen moves on as soon as a card is tapped (no Next button).</summary>
        public bool AutoSubmit { get; private init; }
        /// <summary>False hides the back arrow (the first step, or a step that can't be undone).</summary>
        public bool Back { get; private init; } = true;
        public IReadOnlyList<RuntimeSlide> Slides { get; private init; } = Array.Empty<RuntimeSlide>();
        public RuntimeResend? Resend { get; private init; }

        public static readonly IReadOnlySet<string> Kinds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "slides", "choice", "mobile", "otp", "text", "documents", "complete" };

        /// <summary>The screen of a page's workflowJson; null when it has none, or names a kind the runtime doesn't draw.</summary>
        public static RuntimeScreen? Parse(string? workflowJson)
        {
            if (string.IsNullOrWhiteSpace(workflowJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(workflowJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object || Get(doc.RootElement, "screen") is not { ValueKind: JsonValueKind.Object } s) return null;
                var kind = Str(s, "kind");
                if (kind == null || !Kinds.Contains(kind)) return null;

                var header = Get(s, "header");
                var byRole = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (header is { ValueKind: JsonValueKind.Object } map)
                    foreach (var p in map.EnumerateObject())
                        if (p.Value.ValueKind == JsonValueKind.String) byRole[p.Name] = p.Value.GetString()!;

                return new RuntimeScreen
                {
                    Kind = kind.ToLowerInvariant(),
                    Start = Get(s, "start")?.ValueKind == JsonValueKind.True,
                    Header = header?.ValueKind == JsonValueKind.String ? header.Value.GetString() : null,
                    HeaderByRole = byRole,
                    Title = Str(s, "title"),
                    Description = Str(s, "description"),
                    Background = Str(s, "background"),
                    Logo = Str(s, "logo"),
                    Step = Int(s, "step"),
                    Steps = Int(s, "steps"),
                    SubmitText = Str(s, "submitText"),
                    Note = Str(s, "note"),
                    CountryCode = Str(s, "countryCode"),
                    Phone = Str(s, "phone"),
                    AutoSubmit = Get(s, "autoSubmit")?.ValueKind == JsonValueKind.True,
                    Back = Get(s, "back")?.ValueKind != JsonValueKind.False,
                    Slides = Get(s, "slides") is { ValueKind: JsonValueKind.Array } slides
                        ? slides.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Object)
                            .Select(x => new RuntimeSlide(Str(x, "title"), Str(x, "highlight"), Str(x, "description"), Str(x, "image"), Str(x, "buttonText"))).ToList()
                        : Array.Empty<RuntimeSlide>(),
                    Resend = Get(s, "resend") is { ValueKind: JsonValueKind.Object } r && Str(r, "url") is { } url
                        ? new RuntimeResend(Int(r, "seconds") ?? 30, Str(r, "api"), url, (Str(r, "httpMethod") ?? Str(r, "method") ?? "POST").ToUpperInvariant(),
                            Get(r, "payload") is { ValueKind: JsonValueKind.Object } body ? body.Clone() : null)
                        : null,
                };
            }
            catch (JsonException) { return null; }
        }

        /// <summary>
        /// The header text: a plain header, or the one for the value of <paramref name="roleKey"/> (e.g. Session.RoleKey),
        /// else the "*" entry.
        /// </summary>
        public string? HeaderFor(string? roleKey)
        {
            if (Header != null) return Header;
            if (roleKey != null && HeaderByRole.TryGetValue(roleKey, out var h)) return h;
            return HeaderByRole.TryGetValue("*", out var any) ? any : null;
        }

        /// <summary>
        /// The route of the first page that starts the sign-up flow (screen.start) and that the view lets the visitor
        /// open; null when the snapshot has none, so the product keeps its own sign-up.
        /// </summary>
        public static string? StartRoute(RuntimeView? view)
        {
            if (view == null) return null;
            foreach (var feature in view.Snapshot.Features)
                foreach (var page in feature.Pages)
                    if (Parse(page.WorkflowJson) is { Start: true } && RuntimeRoutes.Normalize(page.Route) is { } route
                        && view.FindOpenPage(route) != null)
                        return route;
            return null;
        }

        /// <summary>Text with {{Session.x}} (the flow's values) filled in; a value that is missing becomes empty.</summary>
        public static string? Fill(string? text, IReadOnlyDictionary<string, string?> session)
        {
            if (string.IsNullOrEmpty(text) || !text.Contains("{{")) return text;
            return RuleEvaluator.Fill(text, Scopes(session));
        }

        /// <summary>The resend call's body with {{Session.x}} filled in.</summary>
        public static Dictionary<string, object?> FillPayload(JsonElement? payload, IReadOnlyDictionary<string, string?> session)
        {
            var body = new Dictionary<string, object?>();
            if (payload is not { ValueKind: JsonValueKind.Object } p) return body;
            var scopes = Scopes(session);
            foreach (var prop in p.EnumerateObject())
                body[prop.Name] = prop.Value.ValueKind == JsonValueKind.String ? RuleEvaluator.Fill(prop.Value.GetString(), scopes) : prop.Value.Clone();
            return body;
        }

        /// <summary>
        /// Plain metadata text as safe markup for the Higgs pieces that draw markup: every character encoded, "\n" a line
        /// break, and the highlight on its own line in the brand style ("brand-name").
        /// </summary>
        public static string Markup(string? text, string? highlight = null)
        {
            var html = WebUtility.HtmlEncode(text ?? "").Replace("\r\n", "\n").Replace("\n", "<br/>");
            if (!string.IsNullOrWhiteSpace(highlight))
                html += (html.Length > 0 ? "<br/>" : "") + "<span class='brand-name'>" + WebUtility.HtmlEncode(highlight) + "</span>";
            return html;
        }

        /// <summary>
        /// A choice field's cards: its options as the metadata wrote them, with description, icon, freeText and placeholder
        /// ([{"value":"Bike","text":"Bike","description":"Driving license required","icon":"fa fa-motorcycle"}]); a plain
        /// ["A","B"] list or the mapped options when there is nothing more.
        /// </summary>
        public static List<HiggsChoiceOption> ChoicesFor(HiggsField field)
        {
            var list = new List<HiggsChoiceOption>();
            if (Raw(field) is { ValueKind: JsonValueKind.Array } raw)
            {
                foreach (var o in raw.EnumerateArray())
                {
                    if (o.ValueKind == JsonValueKind.String) { list.Add(new HiggsChoiceOption { Value = o.GetString()!, Text = o.GetString()! }); continue; }
                    if (o.ValueKind != JsonValueKind.Object) continue;
                    var value = Str(o, "value") ?? Str(o, "id") ?? Str(o, "key");
                    if (value == null) continue;
                    list.Add(new HiggsChoiceOption
                    {
                        Value = value,
                        Text = Str(o, "text") ?? Str(o, "name") ?? Str(o, "label") ?? value,
                        Description = Str(o, "description"),
                        Icon = Str(o, "icon"),
                        FreeText = Get(o, "freeText")?.ValueKind == JsonValueKind.True,
                        Placeholder = Str(o, "placeholder"),
                    });
                }
                if (list.Count > 0) return list;
            }
            if (!string.IsNullOrWhiteSpace(field.OptionsJson))
            {
                try
                {
                    foreach (var o in JsonSerializer.Deserialize<List<HiggsDropDownItem>>(field.OptionsJson) ?? new())
                        if (o.Value != null) list.Add(new HiggsChoiceOption { Value = o.Value, Text = o.Text ?? o.Value });
                }
                catch (JsonException) { }
            }
            return list;
        }

        /// <summary>A file field as a document card: {"icon":"fa fa-id-card","accept":"image/*,.pdf","hint":"..."} in its optionsJson.</summary>
        public static HiggsDocumentItem DocumentFor(HiggsField field)
        {
            var raw = Raw(field);
            var o = raw is { ValueKind: JsonValueKind.Object } obj ? obj : (JsonElement?)null;
            return new HiggsDocumentItem { Field = field, Icon = o is { } a ? Str(a, "icon") : null, Accept = o is { } b ? Str(b, "accept") : null, Hint = o is { } c ? Str(c, "hint") : null };
        }

        private static JsonElement? Raw(HiggsField field)
        {
            if (field.Parameters?.TryGetValue(RuntimeFieldMapper.MetadataOptionsKey, out var v) != true || v is not string json || string.IsNullOrWhiteSpace(json)) return null;
            try { using var doc = JsonDocument.Parse(json); return doc.RootElement.Clone(); }
            catch (JsonException) { return null; }
        }

        private static Dictionary<string, object?> Scopes(IReadOnlyDictionary<string, string?> session) => new(StringComparer.OrdinalIgnoreCase)
        {
            ["Session"] = session.ToDictionary(kv => kv.Key, kv => (object?)kv.Value, StringComparer.OrdinalIgnoreCase),
        };

        private static JsonElement? Get(JsonElement o, string name)
        {
            foreach (var p in o.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p.Value;
            return null;
        }

        private static string? Str(JsonElement o, string name)
            => Get(o, name) is { ValueKind: JsonValueKind.String } v && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString() : null;

        private static int? Int(JsonElement o, string name)
            => Get(o, name) is { } v && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;
    }
}
