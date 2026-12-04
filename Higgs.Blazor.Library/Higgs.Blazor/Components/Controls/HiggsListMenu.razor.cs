using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Higgs.Blazor.Components.Controls
{
	public partial class HiggsListMenu : HiggsComponentWithChildren
	{


		[Parameter]
		public string Title { get; set; }
		[Parameter]
		public string Counter { get; set; }
		[Parameter]
		public string Description { get; set; }

		[Parameter]
		public bool ShowFooter { get; set; }

		[Parameter]
		public string FooterTitle { get; set; }
		[Parameter]
		public string FooterCounter { get; set; }
	}
}
