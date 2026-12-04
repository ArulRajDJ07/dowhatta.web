using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Components.Platform
{
    public partial class StudioLandingPage : HiggsComponentWithChildren
    {
        [Parameter] public RenderFragment Header { get; set; }
        [Parameter] public RenderFragment LeftPanel { get; set; }
        [Parameter] public RenderFragment Footer { get; set; }

        [Parameter] public RenderFragment RightPanel { get; set; }

        [Parameter] public string BackgroundImage { get; set; }
        [Parameter] public bool UseOverlay { get; set; } = true;

        protected string BackgroundStyle =>
          $"background:url('{BackgroundImage}') center/cover no-repeat;";
    }
}

