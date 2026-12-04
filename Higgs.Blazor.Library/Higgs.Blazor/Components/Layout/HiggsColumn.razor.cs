using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Layout
{
    public partial class HiggsColumn : HiggsComponentWithChildren
    {
       
        public bool Expanded  { get; set; } = false;
        protected override string GetComponentCssClass()
        {
            var classList = CSSClass.Create("row");

            if (this.Allign== Allign.CenterAndJustify)
            {
                classList.Add("align-items-center justify-content-around");
            }

            if (this.Allign== Allign.Center)
            {
                classList.Add("align-items-center");
            }
            return "row";
        }
    }
}