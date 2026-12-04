using System.Collections.Generic;

namespace Higgs.Blazor.Components.Platform.Studio.Dashboard.Models
{
    public sealed class HiggsStatCardItem
    {
        #region Properties

        public string Title { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string Delta { get; set; } = string.Empty;
        public bool IsPositive { get; set; }
        public string? IconCss { get; set; }

        #endregion
    }

    public sealed class HiggsCustomerItem
    {
        #region Properties

        public string Name { get; set; } = string.Empty;
        public string UserId { get; set; } = "#1234";
        public string StatusText { get; set; } = "Pending";
        public string BadgeCss { get; set; } = "danger";

        #endregion
    }

    public sealed class HiggsTaskItem
    {
        #region Properties

        public string Text { get; set; } = string.Empty;
        public string BadgeText { get; set; } = "Today";
        public string BadgeCss { get; set; } = "primary";
        public bool IsChecked { get; set; }

        #endregion
    }
}
