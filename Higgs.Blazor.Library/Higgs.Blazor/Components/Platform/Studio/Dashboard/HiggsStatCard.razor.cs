using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsStatCard
    {
        #region Parameters

        [Parameter] public string Title { get; set; } = string.Empty;
        [Parameter] public string Value { get; set; } = string.Empty;
        [Parameter] public string Delta { get; set; } = string.Empty;
        [Parameter] public bool IsPositive { get; set; }
        [Parameter] public string? IconCss { get; set; }

        [Parameter] public string ColCss { get; set; } = "col-xl-3 col-lg-6 col-md-6 col-sm-12";

        #endregion
    }
}
