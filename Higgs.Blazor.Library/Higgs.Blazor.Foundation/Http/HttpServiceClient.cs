using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Common.ResponseModel;
using Higgs.Blazor.Foundation.Http.policies;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Foundation.Session.Storage;

namespace Higgs.Blazor.Foundation.Http;

public class HttpServiceClient(
    HttpClient httpClient,
    BrowserStorage browserStorage,
    IDoWhattaContextService appContextService,
    ITokenService tokenService,
    IApiRetryPolicy apiRetryPolicy)
    : HttpClientBase(httpClient, apiRetryPolicy, browserStorage, appContextService, tokenService), IHttpServiceClient
{
    public async Task<ResponseBase<T>> GetAllAsync<T>(string apiUrl) where T : class
    {
        return await SendAsync<T>(HttpMethod.Get, apiUrl);
    }

    public async Task<ResponseBase<T>> DeleteAsync<T>(string apiUrl) where T : class
    {
        return await SendAsync<T>(HttpMethod.Delete, apiUrl);
    }

    public async Task<ResponseBase<T>> PutAsync<T>(string apiUrl, string payload) where T : class
    {
        return await SendAsync<T>(HttpMethod.Put, apiUrl, data: payload);
    }

    public async Task<ResponseBase<T>> PostDataAsync<T>(string apiUrl, string? payload, long? companyId = null,
        long? projectId = null) where T : class
    {
        if (companyId.HasValue)
        {
            HttpClient.DefaultRequestHeaders.Remove("company_id");
            HttpClient.DefaultRequestHeaders.Add("company_id", Convert.ToString(companyId));
        }

        if (projectId.HasValue)
        {
            HttpClient.DefaultRequestHeaders.Remove("project_id");
            HttpClient.DefaultRequestHeaders.Add("project_id", Convert.ToString(projectId));
        }

        return await SendAsync<T>(HttpMethod.Post, apiUrl, data: payload);
    }
}