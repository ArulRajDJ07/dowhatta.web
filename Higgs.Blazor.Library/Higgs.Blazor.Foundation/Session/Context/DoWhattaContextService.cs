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

                var storedContext = await _BrowserStorage.Get<DoWhattaContext>(AppSetting.AppContext);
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