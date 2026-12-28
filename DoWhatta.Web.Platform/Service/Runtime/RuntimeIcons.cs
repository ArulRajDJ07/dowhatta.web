namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Turns a metadata icon into a Font Awesome 5 (Free, solid) class, for every product:
    /// - a Font Awesome class is used as given ("fas fa-home"; a bare "fa-home" gets "fas ");
    /// - a known icon word ("home", "bike", "megaphone") maps to its class; a bare Font Awesome name with a dash ("chart-line") is used as given;
    /// - with no icon, or an unknown word, the entry's route and name are tried ("tasks", "apartments/add");
    /// - otherwise <see cref="Default"/>.
    /// </summary>
    public static class RuntimeIcons
    {
        public const string Default = "fas fa-th-large";

        // Icon words the metadata uses (and close synonyms) -> Font Awesome 5 Free solid names.
        private static readonly Dictionary<string, string> Words = new(StringComparer.OrdinalIgnoreCase)
        {
            ["home"] = "home", ["house"] = "home", ["dashboard"] = "tachometer-alt", ["gauge"] = "tachometer-alt",
            ["shield"] = "shield-alt", ["admin"] = "user-shield", ["security"] = "shield-alt",
            ["bike"] = "bicycle", ["bicycle"] = "bicycle", ["motorcycle"] = "motorcycle", ["delivery"] = "shipping-fast",
            ["building"] = "building", ["apartment"] = "building", ["apartments"] = "building", ["city"] = "city",
            ["megaphone"] = "bullhorn", ["bullhorn"] = "bullhorn", ["promote"] = "bullhorn", ["campaign"] = "bullhorn",
            ["task"] = "tasks", ["tasks"] = "tasks", ["list"] = "list", ["checklist"] = "clipboard-list",
            ["calendar"] = "calendar-alt", ["availability"] = "calendar-alt", ["listings"] = "calendar-alt", ["bookings"] = "calendar-check", ["booking"] = "calendar-check",
            ["add"] = "plus-circle", ["plus"] = "plus-circle", ["create"] = "plus-circle", ["new"] = "plus-circle",
            ["post"] = "pen", ["edit"] = "pen", ["write"] = "pen",
            ["requests"] = "inbox", ["inbox"] = "inbox", ["messages"] = "comments", ["chat"] = "comments", ["notifications"] = "bell", ["bell"] = "bell",
            ["approvals"] = "check-circle", ["approve"] = "check-circle", ["check"] = "check-circle",
            ["user"] = "user", ["profile"] = "user", ["account"] = "user-circle", ["users"] = "users", ["partners"] = "users", ["team"] = "users", ["people"] = "users",
            ["settings"] = "cog", ["cog"] = "cog", ["gear"] = "cog",
            ["chart"] = "chart-line", ["reports"] = "chart-bar", ["analytics"] = "chart-pie",
            ["search"] = "search", ["map"] = "map-marked-alt", ["location"] = "map-marker-alt",
            ["money"] = "wallet", ["wallet"] = "wallet", ["payments"] = "credit-card", ["orders"] = "shopping-bag", ["cart"] = "shopping-cart",
            ["star"] = "star", ["heart"] = "heart", ["help"] = "question-circle", ["info"] = "info-circle",
            ["onboarding"] = "door-open", ["role"] = "id-badge", ["signout"] = "sign-out-alt", ["logout"] = "sign-out-alt",
        };

        /// <summary>The Font Awesome class for an entry: its icon, else a guess from its route and name, else the default.</summary>
        public static string Resolve(string? icon, string? route = null, string? name = null)
        {
            var given = icon?.Trim();
            if (!string.IsNullOrEmpty(given))
            {
                if (given.Contains("fa-", StringComparison.OrdinalIgnoreCase))
                    return given.StartsWith("fa-", StringComparison.OrdinalIgnoreCase) ? "fas " + given : given;
                if (Words.TryGetValue(given, out var known)) return "fas fa-" + known;
                // A bare Font Awesome name with a dash ("chart-line", "user-edit"): used as given, not guessed from the route.
                if (given.Contains('-') && given.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-')) return "fas fa-" + given;
            }

            // Most specific first: "apartments/add" is an add page, "brand/dashboard" a dashboard.
            var words = (route ?? "").Split('/', '-', '_', ' ').Reverse()
                .Concat((name ?? "").Split(' ', '-', '_'))
                .Where(w => w.Length > 0);
            foreach (var w in words)
                if (Words.TryGetValue(w, out var guess)) return "fas fa-" + guess;
            return Default;
        }
    }
}
