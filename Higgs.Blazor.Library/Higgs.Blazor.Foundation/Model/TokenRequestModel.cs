namespace Higgs.Blazor.Foundation.Model
{
    public class TokenRequestModel
    {
        public string DefaultAccessTokenScopes { get; set; }
        public string TenantURL { get; set; }
        public string BaseUrl { get; set; }
        public string TokenUrl { get; set; }
        public string RefreshTokenUrl { get; set; }
    }
}
