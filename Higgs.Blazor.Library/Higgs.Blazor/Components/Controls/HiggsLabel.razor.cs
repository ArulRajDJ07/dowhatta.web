using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Controls
{
    public partial class HiggsLabel : HiggsComponent
    {

        [Parameter]
        public string Component { get; set; }

        [Parameter]
        public string Text { get; set; } = "";
        protected override string GetComponentCssClass()
        {
            return "rz-label";
        }
    }
}
