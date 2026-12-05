using System.Text;
using Higgs.Blazor.Foundation.Constants;
using Higgs.Blazor.Foundation.Constants.Api;
using Higgs.Blazor.Foundation.Http;
using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Session.Storage;
using Higgs.Blazor.Foundation.Extension;
using Newtonsoft.Json;
using AppContext = Higgs.Blazor.Foundation.Session.Context.DoWhattaContext;

namespace Higgs.Blazor.Foundation.Authentication.Token;

public class TokenService(BrowserStorage browserService, IHttpClientFactory httpClientFactory) : ITokenService
{
    public async Task<TokenModel?> GetRefreshToken()
    {
        var context = await browserService.Get<AppContext>(AppSetting.AppContext);
        if (context == null || string.IsNullOrWhiteSpace(context.TenantApiUrl))
            throw new UnauthorizedAccessException("User context is not available. Please log in.");

        var tokenDto = new TokenDTO
        {
            Token = context.Token,
            RefreshToken = context.RefreshToken
        };
        var postData = JsonConvert.SerializeObject(tokenDto, HttpSettings.Json);
        using var content = new StringContent(postData, Encoding.UTF8, HttpSettings.MediaType);

        var apiUrl = context.TenantApiUrl + Schema.RefreshToken;

        var client = httpClientFactory.CreateClient();
        using var response = await client.PostAsync(apiUrl, content);

        if (!response.IsSuccessStatusCode) return null;
        var data = await response.Content.ReadAsStringAsync();
        var result = JsonConvert.DeserializeObject<TokenDTO>(data);
        return result?.ToModel();
    }

    public async Task<TokenModel?> GetToken(TokenRequestModel tenant, AcquireTokenDTO dto)
    {
        var postData = JsonConvert.SerializeObject(dto, HttpSettings.Json);
        using var content = new StringContent(postData, Encoding.UTF8, HttpSettings.MediaType);

        var client = httpClientFactory.CreateClient();
        using var response = await client.PostAsync(tenant.TokenUrl, content);

        if (!response.IsSuccessStatusCode) return null;
        var data = await response.Content.ReadAsStringAsync();
        var result = JsonConvert.DeserializeObject<TokenDTO>(data);
        return result?.ToModel();
    }

    public Task RevokeToken()
    {
        // Server-side revocation is not implemented yet. Return a completed task
        // so callers can safely await this method.
        return Task.CompletedTask;
    }
}
