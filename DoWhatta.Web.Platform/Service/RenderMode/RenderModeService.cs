using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace DoWhatta.Web.Platform.Service.RenderMode
{
    public interface IRenderModeService
    {
        IComponentRenderMode? GetRenderMode();
        bool IsInteractiveServerEnabled { get; }
    }

    public class RenderModeService : IRenderModeService
    {
        private readonly bool _isInteractiveServerEnabled;

        public RenderModeService(bool isInteractiveServerEnabled)
        {
            _isInteractiveServerEnabled = isInteractiveServerEnabled;
        }

        public bool IsInteractiveServerEnabled => _isInteractiveServerEnabled;

        public IComponentRenderMode? GetRenderMode()
        {
            return _isInteractiveServerEnabled ? Microsoft.AspNetCore.Components.Web.RenderMode.InteractiveServer : null;
        }
    }
}
