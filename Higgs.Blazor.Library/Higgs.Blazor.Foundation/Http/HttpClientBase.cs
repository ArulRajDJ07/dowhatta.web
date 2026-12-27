using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Common.ResponseModel;
using Higgs.Blazor.Foundation.Constants;
using Higgs.Blazor.Foundation.Http.policies;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Foundation.Session.Storage;


namespace Higgs.Blazor.Foundation.Http;

public abstract class HttpClientBase(
    HttpClient httpClient,
    IApiRetryPolicy apiRetryPolicy,
    BrowserStorage browserStorage,
    IDoWhattaContextService appContextService,
    ITokenService tokenService)
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        }
    };

    protected readonly IApiRetryPolicy ApiRetryPolicy = apiRetryPolicy;
    protected readonly HttpClient HttpClient = httpClient;

    protected string AddQueryParams(string url, Dictionary<string, string>? additionalParams)
    {
        var urlQueryParamSeparator = string.Empty;
        if (!url.EndsWith("&") && !url.EndsWith("?") && url.IndexOf("?") < 0)
            urlQueryParamSeparator = "?";
        else if (url.IndexOf("?") > 0 && !url.EndsWith("?") && !url.EndsWith("&"))
            urlQueryParamSeparator = "&";

        return url + urlQueryParamSeparator + GenerateQueryParams(additionalParams);
    }

    protected string GenerateQueryParams(Dictionary<string, string> additionalParams)
    {
        var queryParam = new StringBuilder();
        if (additionalParams?.Any() == true)
        {
            foreach (var param in additionalParams)
                queryParam.Append(
                    $"{WebUtility.UrlEncode(param.Key)}={WebUtility.UrlEncode(param.Value)}&");
            queryParam.Remove(queryParam.Length - 1, 1);
        }

        return queryParam.ToString();
    }

    public void SetToken(string? token)
    {
        if (!string.IsNullOrWhiteSpace(token))
            HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(HttpSettings.AuthenticationHeaderSchema, token);
    }
    protected async Task<ResponseBase<TResponse>> SendAsync<TResponse>(HttpMethod httpMethod, string url,
        Dictionary<string, string>? additionalParams = null, string? data = null,
        CancellationToken cancellationToken = new()) where TResponse : class
    {
        var returnResponseBase = new ResponseBase<TResponse>();
        try
        {
            var apiUrl = AddQueryParams(url, additionalParams);

            var responseContent = string.Empty;

            var policy = ApiRetryPolicy.GetRetryPolicyWithTokenRefresh(RefreshTokenSession);

            var httpResponse = await policy.ExecuteAsync(async c =>
            {
                await SetContextHeaders();
                var httpRequest = new HttpRequestMessage
                {
                    Method = httpMethod,
                    RequestUri = new Uri(apiUrl, UriKind.Absolute)
                };
                if (!string.IsNullOrWhiteSpace(data))
                    httpRequest.Content = new StringContent(data, Encoding.UTF8, "application/json");

                return await HttpClient.SendAsync(httpRequest, cancellationToken);
            }, cancellationToken);


            returnResponseBase.ResponseCode = (int)httpResponse.StatusCode;

            if (httpResponse.StatusCode != HttpStatusCode.NoContent)
            {
                responseContent = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
                returnResponseBase.ContentString = responseContent;
            }

            returnResponseBase.IsSuccessful = httpResponse.IsSuccessStatusCode;

            if (string.IsNullOrWhiteSpace(responseContent)) return returnResponseBase;
            if (typeof(TResponse) == typeof(string))
                returnResponseBase.Data = (dynamic)responseContent;
            else
                returnResponseBase.Data = JsonSerializer.Deserialize<TResponse>(responseContent, _jsonOptions);


        }
        catch (Exception e)
        {
            await HandleException(e, returnResponseBase);
        }
        return returnResponseBase;
    }

    private Task HandleException<TResponse>(Exception exception, ResponseBase<TResponse> returnResponseBase)
        where TResponse : class
    {
        returnResponseBase.IsSuccessful = false;
        returnResponseBase.ErrorMessage = new ApiErrorMessage()
        {
            Message = exception.Message,
            Code = "500"
        };
        return Task.CompletedTask;
    }

    private async Task SetContextHeaders()
    {
        // Ensure context is initialized from storage if not already done
        await appContextService.InitializeAsync();

        DoWhattaContext context;
        if (appContextService is { Current.User: not null } &&
            !string.IsNullOrWhiteSpace(appContextService.Current.User.Email))
            context = appContextService.Current;
        else
        {
            var contextJson = await browserStorage.Get(AppSetting.AppContext);
            context = !string.IsNullOrWhiteSpace(contextJson) 
                ? JsonSerializer.Deserialize<DoWhattaContext>(contextJson) 
                : null;
        }

        if (context == null || string.IsNullOrWhiteSpace(context.Token))
        {
            throw new UnauthorizedAccessException("User context is not available. Please log in.");
        }

        HttpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(HttpSettings.AuthenticationHeaderSchema, context.Token);
    }

    private async Task RefreshTokenSession()
    {
        var contextService = appContextService?.Current != null
            ? appContextService.Current
            : await browserStorage.Get<DoWhattaContext>(AppSetting.AppContext);

        if (contextService == null)
        {
            throw new UnauthorizedAccessException("User context is not available. Please log in.");
        }

        var token = await tokenService.GetRefreshToken();
        // The user signed in again or out while the refresh ran: the session captured above is not the live one any more,
        // so nothing of it is written back (that would put the old user's session over the new one, or back after sign-out).
        if (appContextService != null && !ReferenceEquals(appContextService.Current, contextService))
        {
            if (!string.IsNullOrWhiteSpace(appContextService.Current?.Token)) SetToken(appContextService.Current.Token);
            return;
        }
        if (token != null && appContextService != null)
        {
            appContextService.Current.Token = token.Token;
            appContextService.Current.RefreshToken = token.RefreshToken;
            contextService.Token = token.Token;
            contextService.RefreshToken = token.RefreshToken;
            var serializedObject = JsonSerializer.Serialize(contextService);
            await browserStorage.Set(AppSetting.AppContext, serializedObject);
            SetToken(token?.Token);
        }
    }
}