using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsTaskRow
    {
        #region Parameters

        [Parameter] public string Text { get; set; } = string.Empty;
        [Parameter] public string BadgeText { get; set; } = "Today";
        [Parameter] public string BadgeCss { get; set; } = "primary";
        [Parameter] public bool IsChecked { get; set; }

        #endregion
    }
}
