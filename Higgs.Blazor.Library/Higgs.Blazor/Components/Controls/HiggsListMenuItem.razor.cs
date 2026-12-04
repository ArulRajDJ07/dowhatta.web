using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Higgs.Blazor.Components.Controls
{
	public partial class HiggsListMenuItem : HiggsComponentWithChildren
	{

		[Parameter]
		public string Title { get; set; }

		[Parameter]
		public string Description { get; set; }

		[Parameter]
		public string Path { get; set; }

		[Parameter]
		public ListMenuType Type { get; set; } = ListMenuType.Message;

        [Parameter]
		public string Icon { get; set; }

		[Parameter]
		public DateTime Time { get; set; }

		[Parameter]
		public bool IsActive { get; set; }

	}
}
