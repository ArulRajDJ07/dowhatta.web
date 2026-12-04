using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Module
{
    public partial class HiggsHighlight : HiggsComponentWithChildren
    {

        [Parameter] public string Apptag { get; set; }
        [Parameter] public string Title { get; set; }
        [Parameter] public string Description { get; set; }

        [Parameter] public HighlighterType HighlighterType { get; set; }

        protected override string GetComponentCssClass()
        {
            var classList = CSSClass.Create();

            if (Allign == Allign.CenterAndJustify)
            {
                classList.Add("align-items-center justify-content-around");
            }

            if (Allign == Allign.Center)
            {
                classList.Add("align-items-center");
            }
            return classList.ToString();
        }
    }
}