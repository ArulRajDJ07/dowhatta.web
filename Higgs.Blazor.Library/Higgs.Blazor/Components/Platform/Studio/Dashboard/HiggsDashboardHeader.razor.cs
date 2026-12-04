using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsDashboardHeader
    {
        #region Parameters

        [Parameter] public string Title { get; set; } = "Dashboard";

        #endregion
    }
}
