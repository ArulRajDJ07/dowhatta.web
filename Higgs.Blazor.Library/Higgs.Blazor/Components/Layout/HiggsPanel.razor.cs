using Higgs.Blazor.Common;
using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Layout
{
    public partial class HiggsPanel : HiggsComponentWithChildren
    {

        [Parameter]
        public PanelType PanelType { get; set; }
        protected override string GetComponentCssClass()
        {
            if (this.NoCssClass)
            {
                return string.Empty;
            }

            var classList = CSSClass.Create("");
            classList = CSSBuilder.Background(classList, this.Background);
            classList = CSSBuilder.PanelBlock(classList, this.PanelType);
            classList = CSSBuilder.ProcessBlock(classList, this.ProcessFeatureType);
            classList = CSSBuilder.Background(classList, this.Background);


            if (PanelType != PanelType.Process && PanelType != PanelType.ProcesswithImageBlock)
            {
                classList = CSSBuilder.Allignment(classList, this.Allign);
            }
            
            return classList.ToString();
        }


    }
}