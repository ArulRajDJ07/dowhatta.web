using Higgs.Blazor.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Controls
{
    public partial class HiggsToastCount : HiggsComponentWithChildren
    {
        [Parameter]
        public ToastType Type { get; set; } = ToastType.Cart;

        [Parameter]
        public int Count { get; set; }
    }
}
