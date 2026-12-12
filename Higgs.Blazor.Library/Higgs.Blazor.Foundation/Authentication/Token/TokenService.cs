using System.Text;
using Higgs.Blazor.Foundation.Constants;
using Higgs.Blazor.Foundation.Constants.Api;
using Higgs.Blazor.Foundation.Http;
using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Session.Storage;
using Higgs.Blazor.Foundation.Extension;
using Newtonsoft.Json;
using Higgs.Blazor.Foundation.Authentication.SignIn;
using AppContext = Higgs.Blazor.Foundation.Session.Context.DoWhattaContext;

namespace Higgs.Blazor.Foundation.Authentication.Token;

public class TokenService(BrowserStorage browserService) : ITokenService
{
    public async Task<TokenModel?> GetRefreshToken()
    {
        var context = await browserService.Get<AppContext>(AppSetting.AppContext);
        var client = new HttpClient();
        if (string.IsNullOrWhiteSpace(context.TenantApiUrl)) throw new UnauthorizedAccessException("Invalid");
        var tokenDto = new TokenDTO
        {
            Token = context.Token,
            RefreshToken = context.RefreshToken
        };
        var postData = JsonConvert.SerializeObject(tokenDto, HttpSettings.Json);

        var content = string.IsNullOrWhiteSpace(postData)
            ? new StringContent(postData)
            : new StringContent(postData, Encoding.UTF8, HttpSettings.MediaType);

        var apiUrl = context.TenantApiUrl + Schema.RefreshToken;

        var response = await client.PostAsync(apiUrl, content);

        if (!response.IsSuccessStatusCode) return null;
        var data = await response.Content.ReadAsStringAsync()!;
        var result = JsonConvert.DeserializeObject<TokenDTO>(data);
        return result?.ToModel();
    }

    private static readonly HttpClient SignInHttp = new() { Timeout = TimeSpan.FromSeconds(60) };

    public async Task<SignInResult> RequestTokenAsync(TokenRequestModel tenant, AcquireTokenDTO dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tenant?.TokenUrl))
            return new SignInResult(SignInStatus.Failed);
        try
        {
            var postData = JsonConvert.SerializeObject(dto, HttpSettings.Json);
            using var content = new StringContent(postData, Encoding.UTF8, HttpSettings.MediaType);
            using var response = await SignInHttp.PostAsync(tenant.TokenUrl, content, cancellationToken);

            if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.BadRequest or System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.Forbidden)
                return new SignInResult(SignInStatus.InvalidCredentials);
            if (!response.IsSuccessStatusCode)
                return new SignInResult(SignInStatus.Failed);

            var data = await response.Content.ReadAsStringAsync(cancellationToken);
            var token = JsonConvert.DeserializeObject<TokenDTO>(data)?.ToModel();
            return token == null || string.IsNullOrWhiteSpace(token.Token)
                ? new SignInResult(SignInStatus.Failed)
                : new SignInResult(SignInStatus.Success, token);
        }
        catch (HttpRequestException) { return new SignInResult(SignInStatus.Unreachable); }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested) { return new SignInResult(SignInStatus.Unreachable); }
        catch (JsonException) { return new SignInResult(SignInStatus.Failed); }
    }

    public async Task<TokenModel?> GetToken(TokenRequestModel tenant, AcquireTokenDTO dto)
    {
        var client = new HttpClient();

        var postData = JsonConvert.SerializeObject(dto, HttpSettings.Json);
        client.DefaultRequestHeaders.Add("Access-Control-Allow-Origin", "*");

        var content = string.IsNullOrWhiteSpace(postData)
            ? new StringContent(postData)
            : new StringContent(postData, Encoding.UTF8, HttpSettings.MediaType);

        var response = await client.PostAsync(tenant.TokenUrl, content);

        if (!response.IsSuccessStatusCode) return null;
        var data = await response.Content.ReadAsStringAsync();
        var result = JsonConvert.DeserializeObject<TokenDTO>(data);
        return result?.ToModel();
    }

    public Task RevokeToken()
    {
        return null;
    }
}