namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// What the app shows for "who is signed in" (side menu header, avatar letters): the person's saved name, else
    /// the name of their role (e.g. "Field Partner"), never a bare mobile number. Every product.
    /// </summary>
    public static class RuntimeWho
    {
        /// <summary>True for text that is only a phone number (digits, spaces, +, -, brackets, at least 6 digits).</summary>
        public static bool LooksLikePhoneNumber(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            var digits = 0;
            foreach (var c in text.Trim())
            {
                if (char.IsDigit(c)) digits++;
                else if (c is not (' ' or '+' or '-' or '(' or ')' or '.')) return false;
            }
            return digits >= 6;
        }

        /// <summary>The first text that is a real name: not blank and not a phone number. Empty when there is none.</summary>
        public static string Name(params string?[] candidates)
            => candidates.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c) && !LooksLikePhoneNumber(c))?.Trim() ?? "";

        /// <summary>
        /// The header title: the saved name, else the user's role name(s) from the snapshot's roles (role keys that match
        /// no role, such as the numeric role id in the token, are skipped), else empty.
        /// </summary>
        public static string Title(string? profileName, string? sessionName, IEnumerable<string> roleKeys, IEnumerable<(string Key, string Name)> roles)
        {
            var name = Name(profileName, sessionName);
            if (name.Length > 0) return name;
            var held = new HashSet<string>(roleKeys, StringComparer.OrdinalIgnoreCase);
            var names = roles.Where(r => held.Contains(r.Key) && !string.IsNullOrWhiteSpace(r.Name)).Select(r => r.Name.Trim()).Distinct().ToList();
            return string.Join(" · ", names);
        }
    }
}
