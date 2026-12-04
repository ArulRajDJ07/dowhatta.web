using System;
namespace Higgs.Blazor.Foundation.Communication.Device
{
    public interface IUserAgentService
    {
        Task<bool> IsMobile();
    }
}

