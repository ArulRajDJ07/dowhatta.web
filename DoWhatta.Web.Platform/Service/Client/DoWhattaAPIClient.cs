
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Threading.Tasks;

using System.Net.Http.Headers;
using System.Net;

using Microsoft.Identity.Client;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Newtonsoft.Json;

using Higgs.Blazor.Foundation.Constants.Api;
using Higgs.Blazor.Foundation.Constants;
using Higgs.Blazor.Foundation.Session.Storage;
using Higgs.Blazor.Foundation.Http;
using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Http.policies;
using Higgs.Blazor.Foundation.Common.ResponseModel;
using Higgs.Blazor.Foundation.Session.Context;

using DoWhatta.Web.Platform.Service.Settings;
using DoWhatta.Web.Platform.Service.Client;

namespace DoWhatta.Web.Platform.Service.Client
{
   public class DoWhattaAPIClient<TServiceSettings> : HttpClientBase, IDoWhattaAPIClient<TServiceSettings>
    where TServiceSettings : DoWhattaAPISetting
    {
        private readonly JsonSerializerOptions _jsonOptions;
        public DoWhattaAPIClient(HttpClient _httpClient,IApiRetryPolicy apiRetryPolicy ,BrowserService browserService, BrowserStorage browserStorage, IDoWhattaContextService appContextService,ITokenService tokenService,IOptions<TServiceSettings> internalServiceOptions) :
        base(_httpClient,apiRetryPolicy,browserStorage,appContextService, tokenService)
        {
            _BrowserService = browserService;
            _BrowserStorage = browserStorage;
            _AppContextService = appContextService;

            var serviceSettings = internalServiceOptions.Value;
            _httpClient.BaseAddress = new Uri(serviceSettings.BaseUrl);
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
            }
            };
        }

        #region Fields
        private DoWhattaContext _Context = null;
        private IDoWhattaContextService _AppContextService;
        private AccessToken _AuthToken;
        private BrowserStorage _BrowserStorage;
        private IBrowserService _BrowserService;
        private IAccessTokenProvider _TokenProvider;

        #endregion Fields

        #region Events

        public event EventHandler<Exception> Logout;
        public event EventHandler<Exception> APIError;
        public event EventHandler<string> TokenRefreshed;
        public event EventHandler<ResponseBase<object>> BadRequest;
        public event EventHandler<HttpResponseMessage> ServerError;
        public event EventHandler<HttpResponseMessage> Unauthorized;

        #endregion Events

        public void SetToken(string token)
        {
            if (!string.IsNullOrWhiteSpace(token))
                HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(HttpSettings.AuthenticationHeaderSchema, token);
        }

        public async Task<bool> SetToken(bool isFresh)
        {
            var accessTokenResult = await _TokenProvider.RequestAccessToken();
            if (accessTokenResult.TryGetToken(out var authToken))
            {
                if (authToken == null)
                    return false;

                _AuthToken = authToken;

                if (isFresh)
                {
                    _AppContextService.Current.Token = authToken.Value;
                }
                else
                {
                    _Context = await _BrowserStorage.Get<DoWhattaContext>(AppSetting.AppContext);
                    _Context.Token = authToken.Value;
                    _AppContextService.SetContext(_Context);
                }

                HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(HttpSettings.AuthenticationHeaderSchema, _AuthToken.Value);

                if (_AppContextService == null ||
                    _AppContextService.Current == null ||
                    _AppContextService.Current.User == null ||
                    string.IsNullOrWhiteSpace(_AppContextService?.Current?.User?.Email))
                    await _BrowserService.SaveUserInfo(_AuthToken.Value);
                else
                    await _BrowserService.SaveUserInfo(_AuthToken.Value, _AppContextService.Current.User);

                return true;
            }
            return false;
        }

        private async Task SetRequestHeaders()
        {
            if (_AppContextService != null &&
                _AppContextService.Current != null &&
                _AppContextService.Current.User != null &&
                !string.IsNullOrWhiteSpace(_AppContextService.Current.User.Email))
                _Context = _AppContextService.Current;
            else
                _Context = await _BrowserStorage.Get<DoWhattaContext>(AppSetting.AppContext);

            if (_Context == null || _Context.User == null)
                return;

            //_httpClient.DefaultRequestHeaders.Remove(HttpSettings.Source);
            //_httpClient.DefaultRequestHeaders.Remove(HttpSettings.CompanyId);

            //_httpClient.DefaultRequestHeaders.Add(HttpSettings.Source, AppSetting.Source.ToString());
            //_httpClient.DefaultRequestHeaders.Add(HttpSettings.CompanyId, _Context.User.Email);
        }

        private async Task<bool> RefreshSession()
        {
            try
            {
                HttpResponseMessage response = null;
                for (int i = 0; i < HttpSettings.MaxTryAttempt; i++)
                {
                    await SetRequestHeaders();
                    if (await SetToken(false))
                    {
                        if (_AppContextService != null &&
                            _AppContextService.Current != null &&
                            !string.IsNullOrWhiteSpace(_AppContextService.Current.TenantApiUrl))
                            _Context = _AppContextService.Current;
                        else
                            _Context = await _BrowserStorage.Get<DoWhattaContext>(AppSetting.AppContext);

                        var tenantUrl = _Context.TenantApiUrl + Schema.ApplicationUser + Higgs.Blazor.Foundation.Constants.Api.Action.Get;
                        response = await HttpClient.GetAsync(tenantUrl).ConfigureAwait(false);
                        if (response.IsSuccessStatusCode)
                        {
                            TokenRefreshed?.Invoke(this, _AuthToken.Value);
                            return true;
                        }
                        else if (response.StatusCode == HttpStatusCode.Unauthorized)
                        {
                            Unauthorized?.Invoke(this, response);
                        }
                    }
                }
            }
            catch (MsalUiRequiredException ex)
            {
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                Unauthorized?.Invoke(this, new HttpResponseMessage());
            }

            return false;
        }

        private bool IsServerDown(HttpStatusCode code)
        {
            return (code == HttpStatusCode.Gone ||
                    code == HttpStatusCode.Conflict ||
                    code == HttpStatusCode.NotFound ||
                    code == HttpStatusCode.RequestTimeout ||
                    code == HttpStatusCode.GatewayTimeout);
            //ToDo Need to talk to API and QA team.
        }

        public async Task<T> GetAsync<T>(string apiUrl) where T : class
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiUrl))
                    return default(T);

                await SetRequestHeaders();

                var response = await HttpClient.GetAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    return await ReadData<T>(response);
                }
                else if (IsServerDown(response.StatusCode))
                {
                    ServerError?.Invoke(this, response);
                    if (await RefreshSession())
                        return await GetAsync<T>(apiUrl);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var badResponse = await ReadBadRequest(response);
                    BadRequest?.Invoke(this, badResponse);
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    if (await RefreshSession())
                        return await GetAsync<T>(apiUrl);
                    Unauthorized?.Invoke(this, response);
                }
            }
            catch (MsalClientException ex)
            {
                if (await RefreshSession())
                    return await GetAsync<T>(apiUrl);
            }
            catch (MsalUiRequiredException ex)
            {
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                APIError?.Invoke(this, ex);
            }

            return default(T);
        }

        public async Task<T> GetAllAsync<T>(string apiUrl) where T : class
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiUrl))
                    return default(T);

                await SetRequestHeaders();

                var response = await HttpClient.GetAsync(apiUrl).ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    var stringData = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<T>(stringData);
                }
                else if (IsServerDown(response.StatusCode))
                {
                    ServerError?.Invoke(this, response);
                    if (await RefreshSession())
                        return await GetAllAsync<T>(apiUrl);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var badResponse = await ReadBadRequest(response);
                    BadRequest?.Invoke(this, badResponse);
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    if (await RefreshSession())
                        return await GetAllAsync<T>(apiUrl);
                    Unauthorized?.Invoke(this, response);
                }
            }
            catch (MsalClientException ex)
            {
                if (await RefreshSession())
                    return await GetAsync<T>(apiUrl);
            }
            catch (MsalUiRequiredException ex)
            {
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                APIError?.Invoke(this, ex);
            }
            return default(T);
        }

        public async Task<Stream> GetBlobAsync(string apiUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiUrl))
                    return default(Stream);

                await SetRequestHeaders();

                var response = await HttpClient.GetAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    return await ReadStream(response);
                }
                else if (IsServerDown(response.StatusCode))
                {
                    ServerError?.Invoke(this, response);
                    if (await RefreshSession())
                        return await GetBlobAsync(apiUrl);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var badResponse = await ReadBadRequest(response);
                    BadRequest?.Invoke(this, badResponse);
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    if (await RefreshSession())
                        return await GetBlobAsync(apiUrl);
                    Unauthorized?.Invoke(this, response);
                }
            }
            catch (MsalClientException ex)
            {
                if (await RefreshSession())
                    return await GetBlobAsync(apiUrl);
            }
            catch (MsalUiRequiredException ex)
            {
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                APIError?.Invoke(this, ex);
            }
            return default(Stream);
        }

        public async Task<HttpResponseMessage> GetAsync(string apiUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiUrl))
                    return default(HttpResponseMessage);

                await SetRequestHeaders();

                var response = await HttpClient.GetAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    return response;
                }
                else if (IsServerDown(response.StatusCode))
                {
                    ServerError?.Invoke(this, response);
                    if (await RefreshSession())
                        return await GetAsync(apiUrl);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var badResponse = await ReadBadRequest(response);
                    BadRequest?.Invoke(this, badResponse);
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    if (await RefreshSession())
                        return await GetAsync(apiUrl);
                    Unauthorized?.Invoke(this, response);
                }
            }
            catch (MsalClientException ex)
            {
                if (await RefreshSession())
                    return await GetAsync(apiUrl);
            }
            catch (MsalUiRequiredException ex)
            {
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                APIError?.Invoke(this, ex);
            }
            return default(HttpResponseMessage);
        }

        private async Task<T> ReadData<T>(HttpResponseMessage response) where T : class
        {
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<ResponseBase<T>>(content);
            return result.Data;
        }

        public async Task<ResponseBase<object>> PostAsync(string apiUrl)
        {
            if (string.IsNullOrWhiteSpace(apiUrl))
                return default(ResponseBase<object>);

            return await PostAsync(apiUrl, string.Empty);
        }

        public async Task<ResponseBase<object>> DeleteAsync(string apiUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiUrl))
                    return default(ResponseBase<object>);

                await SetRequestHeaders();

                var response = await HttpClient.DeleteAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    return await ReadGenericData(response);
                }
                else if (IsServerDown(response.StatusCode))
                {
                    ServerError?.Invoke(this, response);
                    if (await RefreshSession())
                        return await DeleteAsync(apiUrl);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var badResponse = await ReadBadRequest(response);
                    BadRequest?.Invoke(this, badResponse);
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    Unauthorized?.Invoke(this, response);
                    if (await RefreshSession())
                        return await DeleteAsync(apiUrl);
                }
            }
            catch (MsalClientException ex)
            {
                if (await RefreshSession())
                    return await DeleteAsync(apiUrl);
            }
            catch (MsalUiRequiredException ex)
            {
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                APIError?.Invoke(this, ex);
            }
            return default(ResponseBase<object>);
        }

        public async Task<ResponseBase<object>> PutAsync<T>(string apiUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiUrl))
                    return default(ResponseBase<object>);

                await SetRequestHeaders();

                var content = new StringContent(string.Empty, UnicodeEncoding.UTF8, HttpSettings.MediaType);

                var response = await HttpClient.PutAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    return await ReadGenericData(response);
                }
                else if (IsServerDown(response.StatusCode))
                {
                    ServerError?.Invoke(this, response);
                    if (await RefreshSession())
                        return await PutAsync<T>(apiUrl);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var badResponse = await ReadBadRequest(response);
                    BadRequest?.Invoke(this, badResponse);
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    Unauthorized?.Invoke(this, response);
                    if (await RefreshSession())
                        return await PutAsync<T>(apiUrl);
                }
            }
            catch (MsalClientException ex)
            {
                await RefreshSession();
                if (await RefreshSession())
                    return await PutAsync<T>(apiUrl);
            }
            catch (MsalUiRequiredException ex)
            {
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                APIError?.Invoke(this, ex);
            }
            return default(ResponseBase<object>);
        }

        private async Task<Stream> ReadStream(HttpResponseMessage response)
        {
            return await response.Content.ReadAsStreamAsync();
        }

        public async Task<ResponseBase<object>> PostAsync(string apiUrl, string payload)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiUrl))
                    return default(ResponseBase<object>);

                await SetRequestHeaders();

                StringContent content = null;

                if (string.IsNullOrWhiteSpace(payload))
                    content = new StringContent(payload);
                else
                    content = new StringContent(payload, UnicodeEncoding.UTF8, HttpSettings.MediaType);

                var response = await HttpClient.PostAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    return await ReadGenericData(response);
                }
                else if (IsServerDown(response.StatusCode))
                {
                    ServerError?.Invoke(this, response);
                    if (await RefreshSession())
                        return await PostAsync(apiUrl);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var badResponse = await ReadBadRequest(response);
                    BadRequest?.Invoke(this, badResponse);
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    Unauthorized?.Invoke(this, response);
                    if (await RefreshSession())
                        return await PostAsync(apiUrl);
                }
            }
            catch (MsalClientException ex)
            {
                if (await RefreshSession())
                    return await PostAsync(apiUrl);
            }
            catch (MsalUiRequiredException ex)
            {
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                APIError?.Invoke(this, ex);
            }
            return default(ResponseBase<object>);
        }

        public async Task<PagedResponse<List<T>>> GetPagedResponseAsync<T>(string apiUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiUrl))
                    return default(PagedResponse<List<T>>);

                await SetRequestHeaders();

                var response = await HttpClient.GetAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    return await ReadPagedData<T>(response);
                }
                else if (IsServerDown(response.StatusCode))
                {
                    ServerError?.Invoke(this, response);
                    if (await RefreshSession())
                        return await GetPagedResponseAsync<T>(apiUrl);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var badResponse = await ReadBadRequest(response);
                    BadRequest?.Invoke(this, badResponse);
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    Unauthorized?.Invoke(this, response);
                    if (await RefreshSession())
                        return await GetPagedResponseAsync<T>(apiUrl);
                }
            }
            catch (MsalClientException ex)
            {
                if (await RefreshSession())
                    return await GetPagedResponseAsync<T>(apiUrl);
            }
            catch (MsalUiRequiredException ex)
            {
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                APIError?.Invoke(this, ex);
            }
            return default(PagedResponse<List<T>>);
        }

        public async Task<ResponseBase<object>> PostBlobAsync(string apiUrl, byte[] bytes)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiUrl))
                    return default(ResponseBase<object>);

                var form = new MultipartFormDataContent
                {
                    { new ByteArrayContent(bytes, 0, bytes.Length), HttpSettings.File, HttpSettings.ProfileImage }
                };

                var response = await HttpClient.PostAsync(apiUrl, form);
                if (response.IsSuccessStatusCode)
                {
                    return await ReadGenericData(response);
                }
                else if (IsServerDown(response.StatusCode))
                {
                    ServerError?.Invoke(this, response);
                    if (await RefreshSession())
                        return await PostBlobAsync(apiUrl, bytes);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var badResponse = await ReadBadRequest(response);
                    BadRequest?.Invoke(this, badResponse);
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    Unauthorized?.Invoke(this, response);
                    if (await RefreshSession())
                        return await PostBlobAsync(apiUrl, bytes);
                }
            }
            catch (MsalClientException ex)
            {
                if (await RefreshSession())
                    return await PostBlobAsync(apiUrl, bytes);
            }
            catch (MsalUiRequiredException ex)
            {
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                APIError?.Invoke(this, ex);
            }
            return default(ResponseBase<object>);
        }

        public async Task<ResponseBase<object>> PutAsync<T>(string apiUrl, object payload)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiUrl))
                    return default(ResponseBase<object>);

                await SetRequestHeaders();

                var content = new StringContent(JsonConvert.SerializeObject(payload), UnicodeEncoding.UTF8, HttpSettings.MediaType);

                var response = await HttpClient.PutAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    return await ReadGenericData(response);
                }
                else if (IsServerDown(response.StatusCode))
                {
                    ServerError?.Invoke(this, response);
                    if (await RefreshSession())
                        return await PutAsync<T>(apiUrl, payload);
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var badResponse = await ReadBadRequest(response);
                    BadRequest?.Invoke(this, badResponse);
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    Unauthorized?.Invoke(this, response);
                    if (await RefreshSession())
                        return await PutAsync<T>(apiUrl, payload);
                }
            }
            catch (MsalClientException ex)
            {
                if (await RefreshSession())
                    return await PutAsync<T>(apiUrl, payload);
            }
            catch (MsalUiRequiredException ex)
            {
                Console.WriteLine(ex.ToString());
                Logout?.Invoke(this, ex);
            }
            catch (Exception ex)
            {
                APIError?.Invoke(this, ex);
            }
            return default(ResponseBase<object>);
        }

        private async Task<ResponseBase<object>> ReadBadRequest(HttpResponseMessage response)
        {
            var result = new ResponseBase<object>();

            await response.Content.ReadAsStringAsync().ContinueWith((Task<string> x) =>
            {
                var errorResponse = JsonConvert.DeserializeObject<APIErrorResponse>(x.Result);
                if (errorResponse != null)
                {
                    result = new ResponseBase<object>() { IsSuccessful = false, Data = errorResponse.Message, ResponseCode = (int)response.StatusCode };
                }
                else
                {
                    var error = JsonConvert.DeserializeObject<ResponseBase<object>>(x.Result);
                    if (error != null)
                        result = new ResponseBase<object>() { IsSuccessful = false, Data = error.ToError(), ResponseCode = (int)response.StatusCode };
                }
            });

            return result;
        }

        private async Task<ResponseBase<object>> ReadGenericData(HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync();

            if (string.IsNullOrEmpty(content))
            {
                return new ResponseBase<object>() { IsSuccessful = true };
            }
            else
            {

                var result = JsonConvert.DeserializeObject<ResponseBase<object>>(content);
                return result;
            }
        }

        private async Task<PagedResponse<List<T>>> ReadPagedData<T>(HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<PagedResponse<List<T>>>(content);
            return result;
        }
    }
}
