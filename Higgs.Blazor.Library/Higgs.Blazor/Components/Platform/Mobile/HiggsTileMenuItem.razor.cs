using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Platform.Mobile
{
    public partial class HiggsTileMenuItem<T> : HiggsComponentWithChildren
    {

        [Parameter]
        public string Title { get; set; }

        [Parameter]
        public T Object { get; set; }

        [Parameter]
        public string Description { get; set; }

        [Parameter]
        public string Path { get; set; }

        [Parameter]
        public TileMenuType Type { get; set; } = TileMenuType.Tile;

        [Parameter]
        public string Icon { get; set; }

        [Parameter]
        public EventCallback<T> OnRedirect { get; set; }

        
        [Parameter]
        public DateTime Time { get; set; }

        [Parameter]
        public bool IsActive { get; set; }


        private async void OnClick(EventArgs Key, string Category)
        {
            try
            {
                await OnRedirect.InvokeAsync(Object);
            }
            finally
            {
            }
            this.StateHasChanged();
        }
    }
}
