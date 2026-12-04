using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Platform
{	
	public partial class StudioMainPage : HiggsComponentWithChildren

	{
		[Parameter]
		public RenderFragment appheader { get; set; }

		[Parameter]
		public RenderFragment appsidebar { get; set; }

		[Parameter]
		public RenderFragment appbody { get; set; }

		[Parameter]
		public bool IsToogled { get; set; }

		[Parameter]
		public RenderFragment apptitle { get; set; }
	}
}
