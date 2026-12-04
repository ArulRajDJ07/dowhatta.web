using Higgs.Blazor.Common;
using Higgs.Blazor.Icon;
using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Controls
{
    public partial class HiggsIcon : HiggsComponentWithChildren
    {
        [Parameter]
        public string Icon { get; set; }
		[Parameter]
		public string Text { get; set; }

        [Parameter]
		public bool IsActive { get; set; } = false;

		[Parameter]
        public IconStyle? IconStyle { get; set; } = Blazor.IconStyle.Light;

        [Parameter]
        public IconType? IconType { get; set; } = Blazor.IconType.Icon;

		[Parameter]
		public string ? IconSize { get; set; } = FontIconSize.Small;
        [Parameter] public EventCallback<MouseEventArgs> OnActionClick { get; set; }

        protected  string GetCssClass()
        {
            var classList = CSSClass.Create("");

            if(this.IconType == Blazor.IconType.Box)
            {
                classList.Add("Higgsicons-Box");
            }
            if (this.IconType == Blazor.IconType.Icon)
            {
                classList.Add("Higgsicons");
            }

            return classList.ToString();
        }

        private async Task AddHandleClick()
        {
            if (OnActionClick.HasDelegate)
            {
                await OnActionClick.InvokeAsync();
            }
        }
    }
}
