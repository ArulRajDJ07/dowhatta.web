using Higgs.Blazor.Rendering;
using Higgs.Blazor;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Module
{
    public partial class HiggsShortFeature : HiggsComponentWithChildren
    {
        [Parameter] public ShortFeature ShortFeatureType { get; set; } = ShortFeature.ShortFeaturewithDescription;

        [Parameter] public string Title { get; set; }

        [Parameter] public string Icon { get; set; }
        [Parameter] public string Description { get; set; }

        [Parameter] public List<LayoutModel> DataSource { get; set; }
    }
}