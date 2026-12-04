using System.Collections.Generic;

namespace DoWhatta.Web.Products.Studio.Core.Entities
{
    public class OnboardingState
    {
        public string ProductIntent { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string TeamSize { get; set; } = string.Empty;
        public List<string> Features { get; set; } = new();
        public string PageName { get; set; } = string.Empty;
        public List<string> Fields { get; set; } = new();
    }
}
