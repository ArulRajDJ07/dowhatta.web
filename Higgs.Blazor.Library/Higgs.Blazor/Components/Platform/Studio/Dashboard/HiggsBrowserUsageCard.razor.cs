using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsBrowserUsageCard
    {
        #region Parameters

        [Parameter] public string Title { get; set; } = "Browser Usage";
        [Parameter] public string BrowserName { get; set; } = "Chrome";
        [Parameter] public string Company { get; set; } = "Google, Inc.";
        [Parameter] public string Value { get; set; } = "35,502";
        [Parameter] public string ChangeText { get; set; } = "12.75%";
        [Parameter] public bool IsPositive { get; set; } = true;

        #endregion
    }
}
