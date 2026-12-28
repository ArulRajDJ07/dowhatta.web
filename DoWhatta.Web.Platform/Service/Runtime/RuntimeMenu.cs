using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>One menu entry: a page the user may open, and any sub-entries under it.</summary>
    public sealed record RuntimeMenuItem(long Id, string Name, string? Icon, string? Route, string? PageKey, IReadOnlyList<RuntimeMenuItem> Children)
    {
        /// <summary>The Font Awesome class to show (<see cref="RuntimeIcons.Resolve"/>).</summary>
        public string IconClass => RuntimeIcons.Resolve(Icon, Route, Name);

        /// <summary>This entry and every entry below it, depth first.</summary>
        public IEnumerable<RuntimeMenuItem> SelfAndDescendants() => new[] { this }.Concat(Children.SelectMany(c => c.SelfAndDescendants()));
    }

    /// <summary>A menu category with its entries. Title is null for entries that belong to no category.</summary>
    public sealed record RuntimeMenuGroup(long? Id, string? Title, string? Icon, IReadOnlyList<RuntimeMenuItem> Items)
    {
        /// <summary>The Font Awesome class to show (<see cref="RuntimeIcons.Resolve"/>).</summary>
        public string IconClass => RuntimeIcons.Resolve(Icon, null, Title);
    }

    /// <summary>The menu a user sees on one platform, built from metadata by <see cref="RuntimeMenuBuilder"/>.</summary>
    public sealed record RuntimeMenu(string Platform, IReadOnlyList<RuntimeMenuGroup> Groups)
    {
        public static readonly RuntimeMenu Empty = new("", Array.Empty<RuntimeMenuGroup>());

        public bool IsEmpty => Groups.Count == 0;

        /// <summary>Every entry that opens a page, in menu order.</summary>
        public IEnumerable<RuntimeMenuItem> Links => Groups.SelectMany(g => g.Items).SelectMany(i => i.SelfAndDescendants()).Where(i => i.Route != null);

        /// <summary>True when <paramref name="route"/> is the entry's page or one below it (e.g. tasks/add under tasks).</summary>
        public static bool IsCurrent(RuntimeMenuItem item, string? route)
        {
            var current = RuntimeRoutes.Normalize(route);
            if (current == null) return false;
            return (item.Route != null && string.Equals(current, item.Route, StringComparison.OrdinalIgnoreCase))
                   || item.Children.Any(c => IsCurrent(c, current));
        }
    }

    /// <summary>The groups the side menu shows.</summary>
    public static class RuntimeSideMenu
    {
        /// <summary>
        /// The menu's categories with their linkable entries. Entries already in the footer bar are left out, unless
        /// <paramref name="full"/> (ProductModule.FullSideMenu): then the side menu lists everything the person may open.
        /// Categories left empty are dropped.
        /// </summary>
        public static List<RuntimeMenuGroup> Groups(RuntimeMenu menu, IReadOnlyCollection<RuntimeMenuItem> footer, bool full)
        {
            var shown = full ? new HashSet<long>() : footer.Select(l => l.Id).ToHashSet();
            return menu.Groups
                .Select(g => g with { Items = g.Items.SelectMany(i => i.SelfAndDescendants()).Where(i => i.Route != null && !shown.Contains(i.Id)).ToList() })
                .Where(g => g.Items.Count > 0)
                .ToList();
        }
    }

    /// <summary>
    /// The one place that decides what menu a user sees (every product; Studio's StudioNavMenuBuilder shape:
    /// category, menu, sub-menu). From the runtime context's navigationModel:
    /// - only visible items, of this platform or of none (an item with no platform shows on every platform);
    /// - only entries whose page the snapshot has and the user may open (a menu with no page of its own stays when
    ///   one of its sub-entries does);
    /// - Category items become groups, Menu items entries; a Menu under a Menu is a sub-entry;
    /// - ordered by displayOrder, then id; entries outside any category come first in an untitled group;
    /// - empty categories are left out.
    /// </summary>
    public static class RuntimeMenuBuilder
    {
        public static RuntimeMenu Build(RuntimeView view) => Build(view, view.Platform);

        public static RuntimeMenu Build(RuntimeView view, string platform)
        {
            var items = view.Context.NavigationModel.Items
                .Where(i => i.IsVisible && OnPlatform(i, platform))
                .ToList();
            var ids = items.Select(i => i.Id).ToHashSet();
            var children = items
                .Where(i => i.ParentId is { } p && ids.Contains(p))
                .GroupBy(i => i.ParentId!.Value)
                .ToDictionary(g => g.Key, g => Ordered(g).ToList());

            var groups = new List<RuntimeMenuGroup>();
            var loose = Ordered(items.Where(i => !IsCategory(i) && (i.ParentId is not { } p || !ids.Contains(p))))
                .Select(i => Entry(i, view, children)).OfType<RuntimeMenuItem>().ToList();
            if (loose.Count > 0) groups.Add(new RuntimeMenuGroup(null, null, null, loose));

            foreach (var category in Ordered(items.Where(i => IsCategory(i) && (i.ParentId is not { } p || !ids.Contains(p)))))
            {
                var entries = (children.TryGetValue(category.Id, out var kids) ? kids : new List<NavigationItemDto>())
                    .Select(i => IsCategory(i) ? null : Entry(i, view, children)).OfType<RuntimeMenuItem>().ToList();
                if (entries.Count > 0) groups.Add(new RuntimeMenuGroup(category.Id, category.Name, Blank(category.Icon), entries));
            }
            return new RuntimeMenu(platform, OncePerPage(groups, view));
        }

        /// <summary>
        /// A page shown in several categories (an Admin who may open the partners' pages, a page two roles share) is listed once:
        /// in the category named like one of the user's own roles ("Admin", "Brand Partner", by role key or name, spaces ignored),
        /// else in the first category that has it. Categories left empty are dropped. Entries with sub-entries are not touched.
        /// </summary>
        private static List<RuntimeMenuGroup> OncePerPage(List<RuntimeMenuGroup> groups, RuntimeView view)
        {
            static string Norm(string? s) => new string((s ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
            var own = view.RoleKeys.Select(Norm)
                .Concat(view.Snapshot.Roles.Where(r => view.RoleKeys.Contains(r.RoleKey)).Select(r => Norm(r.Name)))
                .Where(n => n.Length > 0).ToHashSet();

            var owner = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);   // route -> index of the group that keeps it
            for (var g = 0; g < groups.Count; g++)
                foreach (var item in groups[g].Items.Where(i => i.Route != null && i.Children.Count == 0))
                {
                    var mine = own.Contains(Norm(groups[g].Title));
                    if (!owner.TryGetValue(item.Route!, out var kept) || (mine && !own.Contains(Norm(groups[kept].Title)))) owner[item.Route!] = g;
                }

            return groups
                .Select((group, g) => group with { Items = group.Items.Where(i => i.Route == null || i.Children.Count > 0 || owner[i.Route] == g).ToList() })
                .Where(group => group.Items.Count > 0)
                .ToList();
        }

        private static RuntimeMenuItem? Entry(NavigationItemDto item, RuntimeView view, IReadOnlyDictionary<long, List<NavigationItemDto>> children)
        {
            var subs = (children.TryGetValue(item.Id, out var kids) ? kids : new List<NavigationItemDto>())
                .Where(k => !IsCategory(k))
                .Select(k => Entry(k, view, children)).OfType<RuntimeMenuItem>().ToList();

            // The page: by route, else by page key. Kept only when the user may open it.
            var page = view.FindOpenPage(item.Route) ?? view.FindOpenPage(item.PageKey);
            var route = page != null ? RuntimeRoutes.Normalize(page.Page.Route) ?? RuntimeRoutes.Normalize(item.Route) : null;
            if (route == null && subs.Count == 0) return null;
            return new RuntimeMenuItem(item.Id, item.Name, Blank(item.Icon), route, page?.Page.Key ?? item.PageKey, subs);
        }

        private static bool OnPlatform(NavigationItemDto item, string platform)
            => string.IsNullOrWhiteSpace(item.Platform) || string.Equals(item.Platform, platform, StringComparison.OrdinalIgnoreCase);

        private static bool IsCategory(NavigationItemDto item) => string.Equals(item.Type, "Category", StringComparison.OrdinalIgnoreCase);

        private static IEnumerable<NavigationItemDto> Ordered(IEnumerable<NavigationItemDto> items) => items.OrderBy(i => i.DisplayOrder).ThenBy(i => i.Id);

        private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }
}
