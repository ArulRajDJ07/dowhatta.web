using Higgs.Blazor.Components.Platform.Studio.Dashboard.Models;
using Microsoft.AspNetCore.Components;
using System.Collections.Generic;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsStatCardRow
    {
        #region Parameters

        [Parameter] public IReadOnlyList<HiggsStatCardItem> Items { get; set; } = DefaultItems;

        #endregion

        #region Defaults

        private static readonly IReadOnlyList<HiggsStatCardItem> DefaultItems = new List<HiggsStatCardItem>
        {
            new() { Title = "Today Orders",   Value = "5,472",  Delta = "+427", IsPositive = true,  IconCss = "fe fe-shopping-cart" },
            new() { Title = "Today Earnings", Value = "$7,589", Delta = "-453", IsPositive = false, IconCss = "fe fe-dollar-sign" },
            new() { Title = "Profit Gain",    Value = "$8,943", Delta = "+788", IsPositive = true,  IconCss = "fe fe-trending-up" },
            new() { Title = "Total Earnings", Value = "$57.2M", Delta = "-693", IsPositive = false, IconCss = "fe fe-credit-card" },
        };

        #endregion
    }
}
