using System;
using Newtonsoft.Json;

namespace Higgs.Blazor.Foundation.Http
{
    public static class HttpSettings
    {
        public static readonly string Id = "Id";
        public static readonly string File = "file";
        public static readonly short MaxTryAttempt = 1;
        public static readonly string Source = "Source";
        public static readonly string EntityId = "EntityId";
        public static readonly string CompanyId = "CompanyId";
        public static readonly string BlobFileId = "BlobFileId";
        public static readonly string EntityType = "EntityType";
        public static readonly string Attachment = "Attachment";
        public static readonly string ProfileImage = "Profile.Jpeg";
        public static readonly string MediaType = "application/json";
        public static readonly string AcceptTextplain = "accept: text/plain";
        public static readonly string CertificateIssuer = "CN=localhost";
        public static readonly string AuthenticationHeaderSchema = "Bearer";
        public static readonly JsonSerializerSettings Json = new JsonSerializerSettings { DateTimeZoneHandling = DateTimeZoneHandling.Unspecified };
    }
}

