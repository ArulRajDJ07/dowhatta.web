using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Controls
{
    public partial class HiggsTexBox 
    {
        [Parameter]
        public bool ReadOnly { get; set; }

        [Parameter]
        public bool AutoComplete { get; set; } = true;
        [Parameter]
        public long? MaxLength { get; set; }
        [Parameter]
        public bool Trim { get; set; }
       
    }
}
