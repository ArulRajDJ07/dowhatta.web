using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Controls
{
	public partial class HiggsMenuItem : HiggsComponentWithChildren
	{
		[Parameter]
		public string Path { get; set; }

		[Parameter]
		public string Icon { get; set; }

		[Parameter]
		public int Count { get; set; }

		[Parameter]
		public MenuType Type { get; set; } = MenuType.Icon;

		[Parameter]
		public bool ShowToastCount { get; set; } = false;

		[Parameter]
		public ToastType ToastType { get; set; } = ToastType.Cart;

		private bool IsOpen { get; set; } = false;

		private bool IsActive { get; set; } = false;

		[Parameter]
		public EventCallback<MouseEventArgs> Click { get; set; }

        private bool IsToogle { get; set; } = false;
        [Parameter]
		public EventCallback<bool> OnToogleClick { get; set; }

		void OnToggle()
		{
			IsOpen = !IsOpen;
		}

        bool clicking;
        protected override string GetComponentCssClass()
		{
			var classList = new List<string>();

			classList.Add("dropdown nav-item");

			if(this.Type == MenuType.ContextMenu)
			{
				classList.Add("main-header-notification d-flex");
			}

			if (this.Type == MenuType.ContextMenu)
			{
				classList.Add("main-header-notification d-flex");
			}

			if (this.Type == MenuType.ProfileMenu)
			{
				classList.Add("dropdown main-profile-menu nav nav-item nav-link ps-lg-2");
			}

			return string.Join(" ", classList);
		}

        public async Task OnButtonClick(MouseEventArgs args)
        {

            try
            {
                clicking = true;

                await Click.InvokeAsync(args);
            }
            finally
            {
                clicking = false;
            }
        }

        public async Task OnToogleButton(MouseEventArgs args)
        {

            try
            {
                IsToogle = !IsToogle;

                await OnToogleClick.InvokeAsync(IsToogle);
            }
            finally
            {
                clicking = false;
            }
        }

    }
}
