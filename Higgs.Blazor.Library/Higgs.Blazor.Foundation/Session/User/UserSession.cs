using System;
namespace Higgs.Blazor.Foundation.Session.User
{
    public class UserSession
    {
        public Guid UserId { get; set; }

        public string TenantUrl { get; set; } = string.Empty;

        public string CompanyId { get; set; } = string.Empty;
    }
}

