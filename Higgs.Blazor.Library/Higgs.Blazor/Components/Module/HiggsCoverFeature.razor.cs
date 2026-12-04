using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Module
{
    public partial class HiggsCoverFeature : HiggsComponentWithChildren
    {

        [Parameter]
        public CoverFeatureType CoverFeatureType { get; set; } = CoverFeatureType.Standard;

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
        private async Task OnButtonClick(MouseEventArgs arg)
        {

            try
            {
                 clicking = true;
                 await OnGetStartedClick.InvokeAsync(arg);
            }
            finally
            {
                clicking = false;
            }
        }
    }
}