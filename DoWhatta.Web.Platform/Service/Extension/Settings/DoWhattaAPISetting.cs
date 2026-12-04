using Higgs.Blazor.Foundation.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.Service.Settings
{
    public class DoWhattaAPISetting : BaseHttpSettings
    {
        public string RefreshTokenUrl { get; set; }
        public int ApiRetries { get; set; } = 2;
        public int ApiDelayBetweenRetries { get; set; } = 1;
        public ClientCredentials ClientCredentials { get; set; }
    }


    public class DoWhattaAPIResponse<T>
    {
        public bool IsSuccess { get; set; }
        public string? Message { get; set; }
        public T? Data { get; set; }

        public static DoWhattaAPIResponse<T> Success(T data) => new()
        {
            IsSuccess = true,
            Data = data
        };

        public static DoWhattaAPIResponse<T> Fail(string message) => new()
        {
            IsSuccess = false,
            Message = message
        };
    }

    public class ProductSettings 
    {
        public string Environment { get; set; }
        public int OrganizationId { get; set; }
        public int ProductId { get; set; }
        public string ProductVariant { get; set; }
        public string Title { get; set; } = "AppStars Platform";
        public string Description { get; set; } = "Appstar | Zero-Code Platform - Experience the simplicity of no-code with the power of low-code to embark on an enterprise-wide digital transformation journey.";
    }

    public class ClientCredentials
    {
        public string ClientId { get; set; }
        public string Secret { get; set; }
    }

}
