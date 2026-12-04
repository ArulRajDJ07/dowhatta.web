using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Controls
{
	public partial class HiggsNavMenu<TItem> : NavMenuDataBind<TItem> 
	{
		[Parameter]
		public bool Responsive { get; set; } = true;

		private bool IsOpen { get; set; } = false;

		[Parameter]
		public string Logo { get; set; }

		[Parameter]
		public bool IsToogled { get; set; }

		void OnToggle()
		{
			IsOpen = !IsOpen;
		}

		protected override string GetComponentCssClass()
		{
			var classList = CSSClass.Create("");

			if (IsToogled)
			{
				classList.Add("main-sidemenu is-toggled");
			}
			else
			{
				classList.Add("main-sidemenu is-expanded");
			}

			return string.Join(" ", classList);
		}


		[Parameter]
		public EventCallback<MenuItemEventArgs> Click { get; set; }


		[Parameter]
		public EventCallback<MouseEventArgs> OnRefresh { get; set; }

		[Parameter]
		public RenderFragment Item { get; set; }

		bool clicking;
		public async Task OnButtonClick(MouseEventArgs args)
		{
			try
			{
				clicking = true;

				await OnRefresh.InvokeAsync(args);
			}
			finally
			{
				clicking = false;
			}
		}
	}
}
