using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Layout
{
    public partial class HiggsPage : HiggsComponentWithChildren
    {

        protected override string GetComponentCssClass()
        {
            return "basic-gradient-light";
        }
    }
}