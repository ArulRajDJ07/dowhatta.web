using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Module
{
    public partial class HiggsProcess : HiggsComponentWithChildren
    {
       

        [Parameter] public string Title { get; set; }

        [Parameter] public int Index { get; set; }
        [Parameter] public string Icon { get; set; }
        [Parameter] public string Description { get; set; }

        [Parameter] public List<LayoutModel> DataSource { get; set; }
    }
}