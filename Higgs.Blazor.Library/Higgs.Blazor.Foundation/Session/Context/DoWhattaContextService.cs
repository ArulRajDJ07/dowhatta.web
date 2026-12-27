using System;
using System.Threading.Tasks;
using Higgs.Blazor.Foundation.Communication.Device;
using Higgs.Blazor.Foundation.Session.Storage;
using Higgs.Blazor.Foundation.Constants;

namespace Higgs.Blazor.Foundation.Session.Context
{
    public class DoWhattaContextService : IDoWhattaContextService
    {
        private IUserAgentService _UserAgentService;
        private BrowserStorage _BrowserStorage;
        private DoWhattaContext _Current = new DoWhattaContext();
        private bool _isInitialized = false;
        // Bumped whenever the context is set or cleared. A load from storage that started under an older value is
        // stale (the user signed in or out while it ran) and is dropped, so it can never replace a newer session.
        private int _generation;
        private readonly SemaphoreSlim _initLock = new SemaphoreSlim(1, 1);

        public bool IsMobile
        {
            get; set;
        }

        public DoWhattaContext Current
        {
            get
            {
                // Lazy initialization: if not initialized, attempt to load from storage synchronously
                // This is a fallback for cases where InitializeAsync wasn't called
                if (!_isInitialized && _BrowserStorage != null)
                {
                    // Fire and forget initialization - don't block
                    _ = InitializeAsync();
                }
                return _Current;
            }
        }

        public void SetContext(DoWhattaContext context)
        {
            Interlocked.Increment(ref _generation);
            _Current = context;
            _isInitialized = true;
        }

        public DoWhattaContextService(IUserAgentService userAgentService, BrowserStorage browserStorage)
        {
            _UserAgentService = userAgentService;
            _BrowserStorage = browserStorage;
        }

        public void ClearContext()
        {
            Interlocked.Increment(ref _generation);
            _Current = new DoWhattaContext();
            _isInitialized = false;
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized || _BrowserStorage == null)
                return;

            await _initLock.WaitAsync();
            try
            {
                if (_isInitialized) // Double-check after acquiring lock
                    return;

                var generation = Volatile.Read(ref _generation);
                var storedContext = await _BrowserStorage.Get<DoWhattaContext>(AppSetting.AppContext);
                // The context was set or cleared while the stored one was being read: that read is out of date.
                if (generation != Volatile.Read(ref _generation))
                    return;
                if (storedContext != null && !string.IsNullOrWhiteSpace(storedContext.Token))
                {
                    _Current = storedContext;
                }
                _isInitialized = true;
            }
            finally
            {
                _initLock.Release();
            }
        }
    }
}