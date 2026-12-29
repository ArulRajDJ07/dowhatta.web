using System.Text.RegularExpressions;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Which addresses a link button (a row action with "href" instead of "url") may open. Only https, tel and geo: nothing that runs script or leaves the
    /// app another way (javascript:, data:, http:, file:, mailto: and the rest are refused). Checked on the address after its {{Row.x}} values are filled in,
    /// so a value from the data can never choose the scheme or add a user name to an address.
    /// </summary>
    public static partial class RuntimeLinkRules
    {
        [GeneratedRegex(@"^tel:\+?[0-9][0-9\-().]{2,19}$", RegexOptions.CultureInvariant)] private static partial Regex Tel();
        [GeneratedRegex(@"^geo:-?[0-9]{1,3}(\.[0-9]{1,8})?,-?[0-9]{1,3}(\.[0-9]{1,8})?$", RegexOptions.CultureInvariant)] private static partial Regex Geo();

        /// <summary>The address when it is safe to open, else null.</summary>
        public static string? Safe(string? href)
        {
            if (string.IsNullOrWhiteSpace(href)) return null;
            var value = href.Trim();
            if (value.Any(char.IsControl)) return null;
            if (value.StartsWith("tel:", StringComparison.OrdinalIgnoreCase)) { var tel = Decode(value).Replace(" ", ""); return Tel().IsMatch(tel) ? tel : null; }   // numbers are stored with spaces: "+91 98765 43210"
            if (value.StartsWith("geo:", StringComparison.OrdinalIgnoreCase) && !value.Contains(' ')) return Geo().IsMatch(Decode(value)) ? Decode(value) : null;
            if (value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                && Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
                && string.IsNullOrEmpty(uri.UserInfo) && !string.IsNullOrEmpty(uri.Host))
                return uri.AbsoluteUri;
            return null;
        }

        // A filled-in {{Row.x}} is URL-escaped ("+" becomes %2B, "," %2C); tel and geo read plainly.
        private static string Decode(string value) => Uri.UnescapeDataString(value);
    }
}
