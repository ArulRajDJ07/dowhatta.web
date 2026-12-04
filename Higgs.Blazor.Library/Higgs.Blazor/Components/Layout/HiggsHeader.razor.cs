using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace Higgs.Blazor.Components.Layout
{
    public partial class HiggsHeader : HiggsComponentWithChildren
    {
        [Parameter]
        public RenderFragment Menu { get; set; }

        [Parameter]
        public HeaderType Type { get; set; } = HeaderType.App;

		[Parameter]
		public string  Logo { get; set; }

		[Parameter]
		public bool EnableSearch { get; set; }

		[Parameter]

		public bool ToggleSidebar { get; set; }

		private bool IsToogle { get; set; } = false;

		[Parameter]
		public RenderFragment appmenus { get; set; }

		[Parameter]
		public EventCallback<MouseEventArgs> OnRefresh { get; set; }

		[Parameter]
		public EventCallback<bool> OnToogleSideBar { get; set; }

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

		public async Task OnToogleClick(MouseEventArgs args)
		{

			try
			{
				IsToogle = !IsToogle;
				clicking = true;

				await OnToogleSideBar.InvokeAsync(IsToogle);
			}
			finally
			{
				clicking = false;
			}
		}
	}
}
