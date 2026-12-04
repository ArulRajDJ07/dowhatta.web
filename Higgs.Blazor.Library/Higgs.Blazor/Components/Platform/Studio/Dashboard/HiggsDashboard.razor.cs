using Higgs.Blazor.Components.Platform.Studio.Dashboard.Models;
using Microsoft.AspNetCore.Components;
using System.Collections.Generic;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard
{
    public partial class HiggsDashboard
    {
        #region Parameters

        [Parameter] public string Title { get; set; } = "Dashboard";

        [Parameter] public string WelcomeText { get; set; } = "Hi, Welcome Back";
        [Parameter] public string UserName { get; set; } = "Nick!";
        [Parameter] public string WelcomeDescription { get; set; } = "You have used 85% of free plan storage. Please upgrade your plan to get unlimited storage.";
        [Parameter] public bool ShowWelcomeActionButton { get; set; } = true;
        [Parameter] public string WelcomeActionText { get; set; } = "Upgrade Now";
        [Parameter] public EventCallback WelcomeActionClicked { get; set; }

        [Parameter] public bool ShowWelcomeProgress { get; set; } = true;
        [Parameter] public string WelcomeProgressValue { get; set; } = "0.85";
        [Parameter] public string WelcomeProgressLabel { get; set; } = "85%";

        [Parameter] public string ProjectBudgetTitle { get; set; } = "Project Budget";
        [Parameter] public string ProjectBudgetCanvasId { get; set; } = "budgetChart";

        [Parameter] public IReadOnlyList<HiggsStatCardItem> StatCards { get; set; } = DefaultStatCards;
        [Parameter] public IReadOnlyList<HiggsCustomerItem> RecentCustomers { get; set; } = DefaultCustomers;
        [Parameter] public IReadOnlyList<HiggsTaskItem> MainTasks { get; set; } = DefaultTasks;

        [Parameter] public string BrowserUsageTitle { get; set; } = "Browser Usage";
        [Parameter] public string BrowserName { get; set; } = "Chrome";
        [Parameter] public string BrowserCompany { get; set; } = "Google, Inc.";
        [Parameter] public string BrowserValue { get; set; } = "35,502";
        [Parameter] public string BrowserChangeText { get; set; } = "12.75%";
        [Parameter] public bool BrowserIsPositive { get; set; } = true;

        [Parameter] public string RecentCustomersTitle { get; set; } = "Recent Customers";
        [Parameter] public string MainTasksTitle { get; set; } = "Main Tasks";

        #endregion

        #region Defaults

        private static readonly IReadOnlyList<HiggsStatCardItem> DefaultStatCards = new List<HiggsStatCardItem>
        {
            new() { Title = "Today Orders",   Value = "5,472",  Delta = "+427", IsPositive = true,  IconCss = "fe fe-shopping-cart" },
            new() { Title = "Today Earnings", Value = "$7,589", Delta = "-453", IsPositive = false, IconCss = "fe fe-dollar-sign" },
            new() { Title = "Profit Gain",    Value = "$8,943", Delta = "+788", IsPositive = true,  IconCss = "fe fe-trending-up" },
            new() { Title = "Total Earnings", Value = "$57.2M", Delta = "-693", IsPositive = false, IconCss = "fe fe-credit-card" },
        };

        private static readonly IReadOnlyList<HiggsCustomerItem> DefaultCustomers = new List<HiggsCustomerItem>
        {
            new() { Name = "Samantha Melon", UserId = "#1234", StatusText = "Paid",    BadgeCss = "success" },
            new() { Name = "Allie Grater",   UserId = "#1234", StatusText = "Pending", BadgeCss = "danger"  },
            new() { Name = "Gabe Lackmen",   UserId = "#1234", StatusText = "Pending", BadgeCss = "danger"  },
        };

        private static readonly IReadOnlyList<HiggsTaskItem> DefaultTasks = new List<HiggsTaskItem>
        {
            new() { Text = "accurate information at any given point.", BadgeText = "Today", BadgeCss = "primary" },
            new() { Text = "sharing the information with clients or stakeholders.", BadgeText = "Today", BadgeCss = "primary" },
            new() { Text = "Hearing the information and responding.", BadgeText = "22 hrs", BadgeCss = "primary" },
        };

        #endregion
    }
}
