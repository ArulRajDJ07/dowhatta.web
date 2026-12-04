using DoWhatta.Web.Products.Studio.Core.Entities;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.Studio.Core.Services
{
    public interface INavigationCacheService
    {
        Task<StudioProduct?> GetNavigationAsync();
        Task SetNavigationAsync(StudioProduct navigation);
        void ClearNavigation();
        bool HasNavigation { get; }
    }

    public class NavigationCacheService : INavigationCacheService
    {
        private StudioProduct? _cachedNavigation;
        private readonly object _lock = new object();

        public bool HasNavigation
        {
            get
            {
                lock (_lock)
                {
                    return _cachedNavigation != null;
                }
            }
        }

        public Task<StudioProduct?> GetNavigationAsync()
        {
            lock (_lock)
            {
                return Task.FromResult(_cachedNavigation);
            }
        }

        public Task SetNavigationAsync(StudioProduct navigation)
        {
            lock (_lock)
            {
                _cachedNavigation = navigation;
            }
            return Task.CompletedTask;
        }

        public void ClearNavigation()
        {
            lock (_lock)
            {
                _cachedNavigation = null;
            }
        }
    }
}
