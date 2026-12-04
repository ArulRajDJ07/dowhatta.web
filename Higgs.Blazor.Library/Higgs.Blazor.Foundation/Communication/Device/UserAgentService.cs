using System;
using Microsoft.JSInterop;

namespace Higgs.Blazor.Foundation.Communication.Device
{
    public class UserAgentService : IUserAgentService
    {
        private IJSRuntime _JSRuntime;

        #region Properties

        public async Task<bool> IsMobile()
        {
            return await _JSRuntime.InvokeAsync<bool>("isDevice");
        }

        #endregion Properties

        #region Events

        public event EventHandler<bool> StatusChanged;

        #endregion Events

        #region Constructors

        public UserAgentService(IJSRuntime jsRuntime)
        {
            _JSRuntime = jsRuntime;
        }

        #endregion Constructors
    }
}

