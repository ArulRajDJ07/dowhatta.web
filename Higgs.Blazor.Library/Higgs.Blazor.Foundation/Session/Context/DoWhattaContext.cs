using System;
using Higgs.Blazor.Foundation.Model;

namespace Higgs.Blazor.Foundation.Session.Context
{
    public class DoWhattaContext
    {
        public UserModel User
        {
            get;
            set;
        }

        public string Token
        {
            get;
            set;
        }

        public string RefreshToken
        {
            get;
            set;
        }

        public string TenantApiUrl
        {
            get;
            set;
        }

        public string RefreshTokenUrl
        {
            get;
            set;
        }

        public bool RenderFromBuiltInConsole
        {
            get;
            set;
        }

    }
}

