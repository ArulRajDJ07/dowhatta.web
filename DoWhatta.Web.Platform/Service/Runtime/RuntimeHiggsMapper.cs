using Higgs.Blazor;
using System.Globalization;
using System.Text.Json;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Maps the published runtime snapshot (pages, sections, fields, menus) to Higgs render models
    /// (HiggsDynamicPageModel, HiggsNavGroup). Product-neutral: every product's snapshot maps the same way.
    /// </summary>
    public static class RuntimeHiggsMapper
    {
        /// <summary>Link to a snapshot page inside the app, e.g. "/app/tasks".</summary>
        public static string Href(string? route, string platform)
        {
            var r = RuntimeService.Normalize(route) ?? "";
            return string.Equals(platform, "Portal", StringComparison.OrdinalIgnoreCase) ? $"/app/{r}?platform=Portal" : $"/app/{r}";
        }

        // ---------------------------------------------------------------- menu

        /// <summary>
        /// The user's menu: categories in order, each with the links the user's roles may open. Empty categories
        /// and links to pages the user can't open are left out.
        /// </summary>
        public static List<HiggsNavGroup> ToNavGroups(RuntimeContext context, RuntimeSnapshot? snapshot, string platform)
        {
            var items = (context.NavigationModel?.Items ?? new()).Where(i => i.IsVisible).ToList();
            var roles = context.UserContext?.RoleKeys ?? new();
            var permissions = new HashSet<string>(context.PermissionModel?.Permissions ?? new(), StringComparer.OrdinalIgnoreCase);

            bool CanOpen(RuntimeNavItem item)
            {
                var route = RuntimeService.Normalize(item.Route);
                if (route == null) return false;
                if (permissions.Contains($"page.{route}.view")) return true;
                var page = FindPage(snapshot, route);
                if (page == null) return permissions.Count == 0; // no snapshot to check against
                return page.AllowedRoles.Count == 0 || roles.Any(r => page.AllowedRoles.Contains(r, StringComparer.OrdinalIgnoreCase));
            }

            HiggsNavLink Link(RuntimeNavItem i) => new()
            {
                Name = i.Name ?? i.Route ?? "",
                Icon = Icon(i.Icon, i.Name, i.Route),
                Href = Href(i.Route, platform)
            };

            var groups = new List<HiggsNavGroup>();
            var loose = items.Where(i => !IsCategory(i) && (i.ParentId == null || items.All(p => p.Id != i.ParentId)) && CanOpen(i))
                             .OrderBy(i => i.DisplayOrder).Select(Link).ToList();
            if (loose.Count > 0) groups.Add(new HiggsNavGroup { Links = loose });

            foreach (var category in items.Where(IsCategory).OrderBy(c => c.DisplayOrder))
            {
                var links = items.Where(i => i.ParentId == category.Id && !IsCategory(i) && CanOpen(i))
                                 .OrderBy(i => i.DisplayOrder).Select(Link).ToList();
                if (links.Count > 0)
                    groups.Add(new HiggsNavGroup { Title = category.Name, Icon = Icon(category.Icon, category.Name, null), Links = links });
            }
            return groups;
        }

        private static bool IsCategory(RuntimeNavItem i) => string.Equals(i.Type, "Category", StringComparison.OrdinalIgnoreCase);

        private static readonly Dictionary<string, string> IconNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ["home"] = "fa-home", ["bike"] = "fa-bicycle", ["building"] = "fa-building", ["megaphone"] = "fa-bullhorn",
            ["shield"] = "fa-shield-alt", ["dashboard"] = "fa-chart-line", ["tasks"] = "fa-tasks", ["task"] = "fa-tasks",
            ["apartments"] = "fa-building", ["listings"] = "fa-list", ["bookings"] = "fa-calendar-check",
            ["promote"] = "fa-bullhorn", ["post"] = "fa-pen", ["requests"] = "fa-inbox", ["approvals"] = "fa-check-circle",
            ["add"] = "fa-plus-circle", ["settings"] = "fa-cog", ["profile"] = "fa-user", ["users"] = "fa-users",
            ["partners"] = "fa-users", ["availability"] = "fa-calendar-alt", ["register"] = "fa-id-card"
        };

        /// <summary>Font Awesome classes from the metadata icon name, else guessed from the menu name or route.</summary>
        public static string Icon(string? icon, string? name, string? route)
        {
            if (!string.IsNullOrWhiteSpace(icon))
            {
                if (icon.Contains("fa-")) return icon.Contains(' ') ? icon : "fas " + icon;
                if (IconNames.TryGetValue(icon, out var mapped)) return "fas " + mapped;
                return "fas fa-" + icon.Trim().ToLowerInvariant();
            }
            foreach (var word in $"{name} {route?.Replace('/', ' ')}".Split(' ', StringSplitOptions.RemoveEmptyEntries).Reverse())
                if (IconNames.TryGetValue(word, out var guessed)) return "fas " + guessed;
            if (name != null && name.StartsWith("Add", StringComparison.OrdinalIgnoreCase)) return "fas fa-plus-circle";
            return "fas fa-circle";
        }

        public static RuntimePage? FindPage(RuntimeSnapshot? snapshot, string route)
        {
            if (snapshot == null) return null;
            foreach (var feature in snapshot.Features)
                foreach (var page in feature.Pages)
                    if (string.Equals(RuntimeService.Normalize(page.Route), route, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(RuntimeService.Normalize(page.Key), route, StringComparison.OrdinalIgnoreCase))
                        return page;
            return null;
        }

        // ---------------------------------------------------------------- page

        private static readonly HashSet<HiggsFieldType> DisplayOnlyTypes = new()
        {
            HiggsFieldType.Label, HiggsFieldType.Map, HiggsFieldType.ProgressBar, HiggsFieldType.Button, HiggsFieldType.Link
        };

        /// <summary>Field type from the snapshot's name (e.g. "TextBox", "RadioButton"); TextBox when unknown.</summary>
        public static HiggsFieldType FieldType(string? name)
            => !string.IsNullOrWhiteSpace(name) && Enum.TryParse<HiggsFieldType>(name.Trim(), true, out var t) ? t : HiggsFieldType.TextBox;

        public static HiggsField ToHiggsField(RuntimeField f, int sectionId) => new()
        {
            PageFieldId = f.FieldId,
            PageSectionId = sectionId,
            DisplayName = f.Name ?? "",
            FieldName = f.Name ?? "",
            FieldType = FieldType(f.FieldType),
            Placeholder = f.Placeholder,
            EntityFieldName = f.EntityFieldName ?? f.FieldId.ToString(CultureInfo.InvariantCulture),
            Tooltip = f.Tooltip,
            Value = f.Value,
            DisplayOrder = f.DisplayOrder,
            Row = f.Row,
            Width = f.Width,
            IsRequired = f.IsRequired,
            IsVisible = f.IsVisible,
            IsReadOnly = f.IsReadOnly,
            IsActive = f.IsActive,
            CssClass = f.CssClass,
            OptionsJson = f.OptionsJson
        };

        /// <summary>
        /// Builds the render model for one page. <paramref name="data"/> holds each section's OnLoad result
        /// (by section id): an object for one record, an array for a list, or absent.
        /// </summary>
        public static HiggsDynamicPageModel ToPageModel(RuntimePageMatch match, string? snapshotVersion, IReadOnlyDictionary<int, JsonElement?> data, string platform)
        {
            var model = new HiggsDynamicPageModel
            {
                Title = match.Page.Name ?? "",
                Subtitle = string.IsNullOrWhiteSpace(snapshotVersion) ? match.Feature.Name : $"{match.Feature.Name} Â· v{snapshotVersion}"
            };

            foreach (var section in match.Page.Sections.Where(s => s.IsVisible).OrderBy(s => s.DisplayOrder))
            {
                var fields = section.Fields.Where(f => f.IsVisible && f.IsActive).OrderBy(f => f.Row).ThenBy(f => f.DisplayOrder).ToList();
                var view = new HiggsDynamicSection { Title = section.Name ?? "", Description = section.Description };
                data.TryGetValue(section.SectionId, out var bound);
                var allDisplay = fields.All(f => f.IsReadOnly || DisplayOnlyTypes.Contains(FieldType(f.FieldType)));

                if (bound is { ValueKind: JsonValueKind.Array } list)
                {
                    view.Kind = HiggsDynamicSectionKind.List;
                    view.Rows = list.EnumerateArray().Select(item => fields.Select(f => Display(f, item, platform)).ToList()).ToList();
                    view.Columns = fields.Select(f => f.Name ?? "").ToList();
                    view.EmptyText = $"No {Plural(section.EntityName)} yet";
                }
                else if (bound is { ValueKind: JsonValueKind.Object } record)
                {
                    view.Kind = HiggsDynamicSectionKind.Details;
                    view.Values = fields.Select(f => Display(f, record, platform)).ToList();
                }
                else if (allDisplay && fields.All(f => !DisplayOnlyTypes.Contains(FieldType(f.FieldType))))
                {
                    // Read-only inputs with no data source describe the columns of a list that has no data yet.
                    view.Kind = HiggsDynamicSectionKind.List;
                    view.Columns = fields.Select(f => f.Name ?? "").ToList();
                    view.EmptyText = $"No {Plural(section.EntityName)} yet";
                }
                else if (allDisplay)
                {
                    view.Kind = HiggsDynamicSectionKind.Details;
                    view.Values = fields.Select(f => Display(f, null, platform)).ToList();
                }
                else
                {
                    view.Kind = HiggsDynamicSectionKind.Form;
                    view.Fields = fields.Select(f => ToHiggsField(f, section.SectionId)).ToList();
                    model.CanSave = true;
                }
                model.Sections.Add(view);
            }
            return model;
        }

        private static string Plural(string? entity)
        {
            if (string.IsNullOrWhiteSpace(entity)) return "records";
            var e = entity.Trim().ToLowerInvariant();
            return e.EndsWith('s') ? e : e + "s";
        }

        private static HiggsDisplayValue Display(RuntimeField f, JsonElement? source, string platform)
        {
            var type = FieldType(f.FieldType);
            var value = new HiggsDisplayValue
            {
                Label = f.Name ?? "",
                FieldType = type,
                Row = f.Row,
                Width = f.Width <= 0 ? 12 : f.Width
            };

            if (type is HiggsFieldType.Button or HiggsFieldType.Link)
            {
                value.Href = RuntimeService.Normalize(f.Value) is { } target ? Href(target, platform) : null;
                return value;
            }

            var raw = source != null && f.EntityFieldName != null ? Lookup(source.Value, f.EntityFieldName) : null;
            value.Text = Format(type, raw);
            if (type == HiggsFieldType.ProgressBar)
                value.Percent = double.TryParse(value.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var p) ? p : 0;
            value.IsNumber = type == HiggsFieldType.Label && raw is { ValueKind: JsonValueKind.Number };
            if (source == null && type == HiggsFieldType.Label && string.IsNullOrEmpty(value.Text)) value.Text = f.Value;
            return value;
        }

        private static string? Format(HiggsFieldType type, JsonElement? v)
        {
            if (v == null || v.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
            var e = v.Value;
            switch (type)
            {
                case HiggsFieldType.Currency when e.TryGetDecimal(out var amount):
                    return "â‚¹" + amount.ToString("N0", CultureInfo.GetCultureInfo("en-IN"));
                case HiggsFieldType.ToggleSwitch or HiggsFieldType.Boolean:
                    return e.ValueKind == JsonValueKind.True ? "On" : e.ValueKind == JsonValueKind.False ? "Off" : e.ToString();
                case HiggsFieldType.Date when e.ValueKind == JsonValueKind.String && DateTime.TryParse(e.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d):
                    return d.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
                case HiggsFieldType.Time when e.ValueKind == JsonValueKind.String && TimeSpan.TryParse(e.GetString(), CultureInfo.InvariantCulture, out var t):
                    return DateTime.Today.Add(t).ToString("h:mm tt", CultureInfo.InvariantCulture);
                default:
                    return e.ValueKind == JsonValueKind.String ? e.GetString() : e.ToString();
            }
        }

        /// <summary>Case-insensitive property lookup; dotted paths allowed ("a.b").</summary>
        public static JsonElement? Lookup(JsonElement e, string path)
        {
            JsonElement? cur = e;
            foreach (var part in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
            {
                if (cur is not { ValueKind: JsonValueKind.Object }) return null;
                JsonElement? next = null;
                foreach (var p in cur.Value.EnumerateObject())
                    if (string.Equals(p.Name, part, StringComparison.OrdinalIgnoreCase)) { next = p.Value; break; }
                cur = next;
            }
            return cur;
        }

        /// <summary>The first GET callApi step of a section's OnLoad workflow, if any.</summary>
        public static (string Url, string? ResultPath, string? BindAs)? OnLoadCall(string? workflowJson)
        {
            if (string.IsNullOrWhiteSpace(workflowJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(workflowJson);
                if (!doc.RootElement.TryGetProperty("events", out var events) || !events.TryGetProperty("OnLoad", out var onLoad) || onLoad.ValueKind != JsonValueKind.Array) return null;
                foreach (var step in onLoad.EnumerateArray())
                {
                    if (Str(step, "action") is not "callApi") continue;
                    var method = Str(step, "httpMethod") ?? "GET";
                    var url = Str(step, "url");
                    if (url == null || !method.Equals("GET", StringComparison.OrdinalIgnoreCase)) continue;
                    return (url, Str(step, "resultPath"), Str(step, "bindAs"));
                }
            }
            catch (JsonException) { }
            return null;
        }

        private static string? Str(JsonElement e, string name)
            => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    }
}
