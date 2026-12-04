using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace Higgs.Blazor.Components.Layout
{
    public partial class HiggsFooter : HiggsComponentWithChildren
    {
        [Parameter]
        public FooterType Type { get; set; } = FooterType.FooterWithLink;
    }
}
