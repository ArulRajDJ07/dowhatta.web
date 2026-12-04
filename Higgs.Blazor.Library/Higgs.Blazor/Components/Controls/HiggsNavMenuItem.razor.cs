using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Controls
{
	public partial class HiggsNavMenuItem : HiggsComponentWithChildren
	{

		[Parameter]
		public string Title { get; set; }

		[Parameter]
		public string Path { get; set; }

		[Parameter]
		public string Icon { get; set; }

		[Parameter]
		public int Count { get; set; }

		[Parameter]
		public NavMenuType Type { get; set; } = NavMenuType.Category;

		[Parameter]
		public bool ShowToastCount { get; set; } = false;

		[Parameter]
		public ToastType ToastType { get; set; } = ToastType.Cart;

        [Parameter] 
		public bool IsOpen { get; set; } = false;

		[Parameter]
		public bool IsActive { get; set; } = false;

		[Parameter]
		public EventCallback<MouseEventArgs> Click { get; set; }

        [Parameter]
        public EventCallback<string> OnRedirect { get; set; }

        private bool IsToogle { get; set; } = false;
		[Parameter]
		public EventCallback<bool> OnToogleClick { get; set; }

		[CascadingParameter(Name = "IsSidebarToggled")]
		public bool IsSidebarToggled { get; set; } = false;

        public async Task OnToggle()
		{
			if (!IsSidebarToggled)
			{
				IsOpen = !IsOpen;
			}
			
			if(this.Path != null )
			{
                try
                {
                    clicking = true;
                    IsActive = true;
                    await OnRedirect.InvokeAsync(this.Path);
                }
                finally
                {
                    clicking = false;
                }
            }
		}

		void OnLinkClick()
		{
			IsActive = !IsActive;
		}

		bool clicking;
		protected override string GetComponentCssClass()
		{
			var classList = new List<string>();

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
