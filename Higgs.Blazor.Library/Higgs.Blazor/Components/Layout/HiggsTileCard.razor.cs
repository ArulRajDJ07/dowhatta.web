using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Layout
{
    public partial class HiggsTileCard : HiggsComponentWithChildren
    {
        [Parameter] public string Title { get; set; }
        [Parameter] public string Description { get; set; }
    }
}
