using System;
using System.Collections.Generic;
using System.Linq;
using Higgs.Blazor.Common;

namespace Higgs.Blazor.Services
{
    /// <summary>
    /// The signed-in user's menu (role-based, from metadata), shared between the page that loads it and the
    /// layout that draws it (bottom bar / side menu). Scoped: one per circuit.
    /// </summary>
    public class HiggsNavigationState
    {
        public IReadOnlyList<HiggsNavGroup> Groups { get; private set; } = Array.Empty<HiggsNavGroup>();

        /// <summary>Href of the page on screen, to highlight its link.</summary>
        public string? ActiveHref { get; private set; }

        public bool HasMenu => Groups.Any(g => g.Links.Count > 0);

        public event Action? Changed;

        public void Set(IEnumerable<HiggsNavGroup> groups, string? activeHref = null)
        {
            Groups = groups.Where(g => g.Links.Count > 0).ToList();
            SetActive(activeHref, notify: false);
            Changed?.Invoke();
        }

        public void SetActive(string? href, bool notify = true)
        {
            ActiveHref = href;
            foreach (var link in Groups.SelectMany(g => g.Links))
                link.IsActive = href != null && string.Equals(Trim(link.Href), Trim(href), StringComparison.OrdinalIgnoreCase);
            if (notify) Changed?.Invoke();
        }

        public void Clear()
        {
            Groups = Array.Empty<HiggsNavGroup>();
            ActiveHref = null;
            Changed?.Invoke();
        }

        private static string Trim(string s)
        {
            var q = s.IndexOf('?');
            return (q >= 0 ? s[..q] : s).Trim('/');
        }
    }
}
