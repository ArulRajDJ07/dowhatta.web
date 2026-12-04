using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsRecentCustomerRow
    {
        #region Parameters

        [Parameter] public string Name { get; set; } = string.Empty;
        [Parameter] public string UserId { get; set; } = "#1234";
        [Parameter] public string StatusText { get; set; } = "Pending";
        [Parameter] public string BadgeCss { get; set; } = "danger";

        #endregion
    }
}
