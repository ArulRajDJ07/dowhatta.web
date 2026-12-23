namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Values a flow keeps between pages for one user's visit ({{Session.x}}): setValue steps write them, for example the
    /// chosen role or the phone number during onboarding, and later pages read them. They live only as long as the
    /// browser tab's connection (one per circuit) and are never stored.
    /// </summary>
    public interface IRuntimeSessionValues
    {
        IReadOnlyDictionary<string, string?> All { get; }
        void Set(string name, string? value);
        void Remove(string name);
        void Clear();
    }

    public sealed class RuntimeSessionValues : IRuntimeSessionValues
    {
        private readonly Dictionary<string, string?> _values = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _gate = new();

        public IReadOnlyDictionary<string, string?> All
        {
            get { lock (_gate) return new Dictionary<string, string?>(_values, StringComparer.OrdinalIgnoreCase); }
        }

        public void Set(string name, string? value)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            lock (_gate) _values[name.Trim()] = value;
        }

        public void Remove(string name)
        {
            lock (_gate) _values.Remove(name);
        }

        public void Clear()
        {
            lock (_gate) _values.Clear();
        }
    }
}
