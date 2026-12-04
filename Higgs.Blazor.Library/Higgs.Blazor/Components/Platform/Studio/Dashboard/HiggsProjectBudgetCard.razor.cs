using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsProjectBudgetCard
    {
        #region Parameters

        [Parameter] public string Title { get; set; } = "Project Budget";
        [Parameter] public string CanvasId { get; set; } = "budgetChart";
        [Parameter] public string? FooterNote { get; set; }

        #endregion
    }
}
