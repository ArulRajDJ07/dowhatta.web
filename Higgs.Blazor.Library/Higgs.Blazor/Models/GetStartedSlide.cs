using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Models
{
    /// <summary>
    /// Represents a single slide in the GetStarted carousel
    /// </summary>
    public class GetStartedSlide
    {
        public int Order { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string BackgroundImage { get; set; }
        public string ButtonText { get; set; }
        public bool IsActive { get; set; }
    }
}
