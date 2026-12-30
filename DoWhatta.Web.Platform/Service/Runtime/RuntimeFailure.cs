using DoWhatta.Web.Platform.Service.ProductApi;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>What went wrong while loading the runtime metadata, as the user should see it.</summary>
    public enum RuntimeFailureKind
    {
        /// <summary>Nobody is signed in, or the session ended (401): sign in again.</summary>
        SignedOut,
        /// <summary>Signed in, but no page is open to the user here (403, or the API found no landing or menu page).</summary>
        NoAccess,
        /// <summary>The product has no published snapshot yet (404).</summary>
        NotPublished,
        /// <summary>The app itself isn't set up: no Product API address, or no licensed organization/product.</summary>
        NotSetUp,
        /// <summary>The API couldn't be reached (network, timeout).</summary>
        Offline,
        /// <summary>The API failed (500 and other errors).</summary>
        ServerError,
    }

    /// <summary>
    /// Turns a failed runtime load into one of a few screens. The page for each kind is shared by every product
    /// (/no-access, /app-problem/{kind}); sign-in problems go to the sign-in page.
    /// </summary>
    public static class RuntimeFailure
    {
        public static RuntimeFailureKind Classify(RuntimeLoadError error) => error.Status switch
        {
            ProductApiStatus.Unauthorized => RuntimeFailureKind.SignedOut,
            ProductApiStatus.Forbidden => RuntimeFailureKind.NoAccess,
            ProductApiStatus.NotFound => RuntimeFailureKind.NotPublished,
            ProductApiStatus.NotConfigured or ProductApiStatus.NoProduct => RuntimeFailureKind.NotSetUp,
            ProductApiStatus.Unreachable => RuntimeFailureKind.Offline,
            _ when IsNoPages(error) => RuntimeFailureKind.NoAccess,
            _ => RuntimeFailureKind.ServerError,
        };

        /// <summary>
        /// The API answers 500 (SnapshotValidationException "LandingRoute is undefined and navigation has no routable
        /// items") when the user has no page on the platform, e.g. a Mobile-only role opening the Portal. That is
        /// "no access", not a server fault. Matched on the exception text until the API returns a 403/ProblemDetails.
        /// </summary>
        public static bool IsNoPages(RuntimeLoadError error)
        {
            var text = $"{error.ProblemTitle} {error.ProblemDetail}";
            return text.Contains("SnapshotValidationException", StringComparison.OrdinalIgnoreCase) &&
                   (text.Contains("no routable items", StringComparison.OrdinalIgnoreCase) ||
                    text.Contains("LandingRoute is undefined", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The page to show for a failure. <paramref name="returnUrl"/> is where "Try again" goes; <paramref name="platform"/> lets the no-access page say which platform ("Portal") the role has no pages on.</summary>
        public static string PathFor(RuntimeFailureKind kind, string? returnUrl = null, string? platform = null) => kind switch
        {
            RuntimeFailureKind.SignedOut => "/",
            RuntimeFailureKind.NoAccess => string.Equals(platform, "Portal", StringComparison.OrdinalIgnoreCase) ? "/no-access?platform=Portal" : "/no-access",
            _ => $"/app-problem/{kind.ToString().ToLowerInvariant()}" +
                 (string.IsNullOrWhiteSpace(returnUrl) ? "" : $"?returnUrl={Uri.EscapeDataString(LocalOnly(returnUrl))}"),
        };

        public static (string Title, string Message, bool CanRetry) Describe(RuntimeFailureKind kind) => kind switch
        {
            RuntimeFailureKind.SignedOut => ("Please sign in again", "Your session has ended.", false),
            RuntimeFailureKind.NoAccess => ("You don't have access yet", "No page in this app is open to your role yet.", true),
            RuntimeFailureKind.NotPublished => ("This app isn't published yet", "Its pages haven't been published. Please check back soon.", true),
            RuntimeFailureKind.NotSetUp => ("This app isn't set up", "It has no licensed product or API address configured. Please contact your administrator.", false),
            RuntimeFailureKind.Offline => ("We can't reach the server", "Check your connection, then try again.", true),
            _ => ("Something went wrong", "The app couldn't load. Please try again in a moment.", true),
        };

        public static RuntimeFailureKind? Parse(string? kind)
            => Enum.TryParse<RuntimeFailureKind>(kind, ignoreCase: true, out var k) ? k : null;

        /// <summary>Only app-relative return paths, so the page can't be used to send users elsewhere.</summary>
        public static string LocalOnly(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return "/app";
            var u = url.Trim();
            return u.StartsWith('/') && !u.StartsWith("//") && !u.StartsWith("/\\") ? u : "/app";
        }
    }
}
