using Higgs.Blazor.Components.Platform.Studio.Dashboard.Models;
using Microsoft.AspNetCore.Components;
using System.Collections.Generic;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsRecentCustomersCard
    {
        #region Parameters

        [Parameter] public string Title { get; set; } = "Recent Customers";
        [Parameter] public IReadOnlyList<HiggsCustomerItem> Items { get; set; } = DefaultItems;

        #endregion

        #region Defaults

        private static readonly IReadOnlyList<HiggsCustomerItem> DefaultItems = new List<HiggsCustomerItem>
        {
            new() { Name = "Samantha Melon", UserId = "#1234", StatusText = "Paid",    BadgeCss = "success" },
            new() { Name = "Allie Grater",   UserId = "#1234", StatusText = "Pending", BadgeCss = "danger"  },
            new() { Name = "Gabe Lackmen",   UserId = "#1234", StatusText = "Pending", BadgeCss = "danger"  },
        };

        #endregion
    }
}
