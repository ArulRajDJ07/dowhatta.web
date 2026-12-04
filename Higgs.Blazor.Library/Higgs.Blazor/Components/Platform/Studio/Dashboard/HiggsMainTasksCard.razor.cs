using Higgs.Blazor.Components.Platform.Studio.Dashboard.Models;
using Microsoft.AspNetCore.Components;
using System.Collections.Generic;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsMainTasksCard
    {
        #region Parameters

        [Parameter] public string Title { get; set; } = "Main Tasks";
        [Parameter] public IReadOnlyList<HiggsTaskItem> Items { get; set; } = DefaultItems;

        #endregion

        #region Defaults

        private static readonly IReadOnlyList<HiggsTaskItem> DefaultItems = new List<HiggsTaskItem>
        {
            new() { Text = "accurate information at any given point.", BadgeText = "Today", BadgeCss = "primary" },
            new() { Text = "sharing the information with clients or stakeholders.", BadgeText = "Today", BadgeCss = "primary" },
            new() { Text = "Hearing the information and responding.", BadgeText = "22 hrs", BadgeCss = "primary" },
        };

        #endregion
    }
}
