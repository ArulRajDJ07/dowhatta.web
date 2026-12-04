using Microsoft.AspNetCore.Components;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsWelcomeCard
    {
        #region Parameters

        [Parameter] public string WelcomeText { get; set; } = "Hi, Welcome Back";
        [Parameter] public string UserName { get; set; } = "Nick!";
        [Parameter] public string Description { get; set; } = "You have used 85% of free plan storage. Please upgrade your plan to get unlimited storage.";
        [Parameter] public bool ShowActionButton { get; set; } = true;
        [Parameter] public string ActionText { get; set; } = "Upgrade Now";
        [Parameter] public EventCallback ActionClicked { get; set; }

        [Parameter] public bool ShowProgress { get; set; } = true;
        [Parameter] public string ProgressValue { get; set; } = "0.85";
        [Parameter] public int ProgressThickness { get; set; } = 8;
        [Parameter] public string ProgressColor { get; set; } = "#38cab3";
        [Parameter] public string ProgressLabel { get; set; } = "85%";

        #endregion

        #region Events

        protected async Task OnActionClicked()
        {
            if (ActionClicked.HasDelegate)
            {
                await ActionClicked.InvokeAsync();
            }
        }

        #endregion
    }
}
