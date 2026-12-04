using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Module
{
    public partial class HiggsProductList : HiggsComponentWithChildren
    {

        [Parameter]
        public ProductListingType ProductListingType { get; set; } = ProductListingType.ListingwithImage;

        [Parameter] public string Title { get; set; }

        [Parameter] public string AppTag { get; set; }

        [Parameter] public int Index { get; set; }
        [Parameter] public string Image { get; set; }
        [Parameter] public string Action { get; set; }
        [Parameter] public string Icon { get; set; }
        [Parameter] public string Description { get; set; }

        [Parameter] public List<LayoutModel> DataSource { get; set; }

        [Parameter]
        public EventCallback<MouseEventArgs> OnGetStartedClick { get; set; }

        bool clicking;
        public async Task OnButtonClick(MouseEventArgs args)
        {

            try
            {
                clicking = true;
                await OnGetStartedClick.InvokeAsync(args);
            }
            finally
            {
                clicking = false;
            }
        }
    }
}
