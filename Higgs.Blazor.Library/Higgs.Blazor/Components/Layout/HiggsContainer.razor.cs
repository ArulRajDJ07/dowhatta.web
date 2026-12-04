using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Layout
{
    public partial class HiggsContainer : HiggsComponentWithChildren
    {
       
        protected override string GetComponentCssClass()
        {
            return "rz-layout";
        }
    }
}