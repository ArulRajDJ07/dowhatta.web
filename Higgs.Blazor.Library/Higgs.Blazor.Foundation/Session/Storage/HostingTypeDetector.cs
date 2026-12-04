using System;

namespace Higgs.Blazor.Foundation.Session.Storage
{
    /// <summary>
    /// Service to detect the current Blazor hosting type
    /// </summary>
    public interface IHostingTypeDetector
    {
        HostingType GetHostingType();
        bool IsWebAssembly();
        bool IsBlazorWeb();
    }

    public class HostingTypeDetector : IHostingTypeDetector
    {
        private readonly HostingType _hostingType;

        public HostingTypeDetector()
        {
            // Detect if we're running in WebAssembly by checking the OS description
            var isWebAssembly = System.Runtime.InteropServices.RuntimeInformation.OSDescription.Contains("Browser");
            _hostingType = isWebAssembly ? HostingType.WebAssembly : HostingType.BlazorWeb;
        }

        public HostingType GetHostingType() => _hostingType;

        public bool IsWebAssembly() => _hostingType == HostingType.WebAssembly;

        public bool IsBlazorWeb() => _hostingType == HostingType.BlazorWeb;
    }
}
