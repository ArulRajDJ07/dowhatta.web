using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Module
{
    public partial class HiggsFeature : HiggsComponentWithChildren
    {

        [Parameter]
        public FeatureType FeatureType { get; set; } = FeatureType.FeatureLong5;

        [Parameter] public string Title { get; set; }
        [Parameter] public string Action { get; set; }
        [Parameter] public string Image { get; set; }
        [Parameter] public int Index { get; set; }
        [Parameter] public string Icon { get; set; }
        [Parameter] public string Description { get; set; }

        [Parameter] public List<LayoutModel> DataSource { get; set; }
    }
}