using System;

namespace Higgs.Blazor.Foundation.Model
{
    public class UserModel : BaseModel
    {
        public string FirstName { get; set; }

        public string LastName { get; set; }

        public string Email { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public string TenantApiUrl { get; set; }

        public string RefreshTokenUrl { get; set; }

        public TokenRequestModel Tenant { get; set; }

        public string FullName
        {
            get
            {
                return FirstName + " " + LastName;
            }
        }
    }
}

