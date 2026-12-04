using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Higgs.Blazor.Components.Controls
{
	public partial class HiggsMenu : HiggsComponentWithChildren
	{
        [Parameter]
        public bool Responsive { get; set; } = true;

		[Parameter]
		public RenderFragment Items { get; set; }

		private bool IsOpen { get; set; } = false;


        void OnToggle()
        {
            IsOpen = !IsOpen;
        }
        
        protected override string GetComponentCssClass()
        {
			var classList = new List<string>();

			classList.Add("nav nav-item header-icons navbar-nav-right ms-auto");

			return string.Join(" ", classList);
		}


        [Parameter]
        public EventCallback<MenuItemEventArgs> Click { get; set; }
    }
}
