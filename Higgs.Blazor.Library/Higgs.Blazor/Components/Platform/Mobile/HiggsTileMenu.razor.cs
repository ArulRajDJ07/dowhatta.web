using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Platform.Mobile
{
    public partial class HiggsTileMenu<TItem> : TileMenuDataBind<TItem>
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
        public TileMenuType Type { get; set; } = TileMenuType.Tile;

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
    }
}
