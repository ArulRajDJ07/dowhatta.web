using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Models
{
    /// <summary>
    /// Represents a role option for partner selection during onboarding
    /// </summary>
    public class RoleOption
    {
        public PartnerRole Role { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string IconPath { get; set; }
        public string IconClass { get; set; }
        public bool IsEnabled { get; set; } = true;
        /// <summary>The value kept when this card is chosen, for roles that come from metadata (no <see cref="Role"/>).</summary>
        public string Value { get; set; }
    }
}
