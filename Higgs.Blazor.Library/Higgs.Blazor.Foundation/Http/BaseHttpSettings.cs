using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Foundation.Http
{
    public class BaseHttpSettings
    {
        public string BaseUrl { get; set; }

        public string? TokenUrl { get; set; }

        public AuthenticationType AuthType { get; set; }

        public ServiceCredential? ServiceCredential { get; set; }

        public int ApiRetries { get; set; } = 2;


        public int DelayBetweenApiRetries { get; set; } = 1;
    }


    public enum AuthenticationType
    {
        ApiServiceKey,
        JwtBearerAzureAD,
        JwtBearer,
        ApiEventServiceKey
    }

    public class ServiceCredential
    {
        public string UserName { get; set; }

        public string Password { get; set; }

        public string HeaderName { get; set; }

        public string ServiceKey { get; set; }
    }
}
