using DoWhatta.Web.Platform.Service.ProductApi;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>Who is signed in, for the app header: GET api/product/profile/me.</summary>
    public sealed record RuntimeProfileInfo(string? DisplayName, string? PhotoFileId);

    public interface IRuntimeProfile
    {
        /// <summary>The signed-in user's name and profile picture (file id), or null when the API has none or can't be reached.</summary>
        Task<RuntimeProfileInfo?> GetAsync(CancellationToken cancellationToken = default);

        /// <summary>Drops the kept profile (after a save that may have changed the name or picture); the header asks again.</summary>
        void Forget();

        /// <summary>Raised by Forget, so the header can read the profile again.</summary>
        event Action? Forgotten;
    }

    /// <summary>
    /// Reads the profile once and keeps it for a few minutes per circuit, so the header doesn't ask on every page. A failure
    /// (signed out, offline, a Product API without the endpoint) is not kept: the next page asks again and the header shows
    /// the person's initials meanwhile. Only used by products that turn on ProductModule.ProfileAvatar.
    /// </summary>
    public sealed class RuntimeProfile : IRuntimeProfile
    {
        public static readonly TimeSpan KeepFor = TimeSpan.FromMinutes(5);

        private readonly IProductApiClient _api;
        private readonly Func<DateTime> _now;
        private RuntimeProfileInfo? _kept;
        private DateTime _keptAt;

        public RuntimeProfile(IProductApiClient api) : this(api, () => DateTime.UtcNow) { }
        public RuntimeProfile(IProductApiClient api, Func<DateTime> now) { _api = api; _now = now; }

        public async Task<RuntimeProfileInfo?> GetAsync(CancellationToken cancellationToken = default)
        {
            if (_kept != null && _now() - _keptAt < KeepFor) return _kept;
            var result = await _api.GetAsync<RuntimeProfileInfo>("api/product/profile/me", cancellationToken);
            if (!result.Succeeded || result.Value == null) return null;
            _kept = result.Value;
            _keptAt = _now();
            return _kept;
        }

        public event Action? Forgotten;

        public void Forget()
        {
            _kept = null;
            Forgotten?.Invoke();
        }
    }
}
