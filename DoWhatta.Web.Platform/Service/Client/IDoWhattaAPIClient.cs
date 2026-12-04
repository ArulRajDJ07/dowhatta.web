using DoWhatta.Web.Platform.Service.Settings;
using Higgs.Blazor.Foundation.Common.ResponseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.Service.Client
{
     public interface IDoWhattaAPIClient<TServiceSettings> where TServiceSettings : DoWhattaAPISetting
    {

        event EventHandler<Exception> Logout;
        event EventHandler<Exception> APIError;
        event EventHandler<string> TokenRefreshed;
        event EventHandler<ResponseBase<object>> BadRequest;
        event EventHandler<HttpResponseMessage> ServerError;
        event EventHandler<HttpResponseMessage> Unauthorized;


        void SetToken(string token);

        Task<bool> SetToken(bool isFresh);

        //Task<bool> SetTokenDemo(string token);

        Task<Stream> GetBlobAsync(string apiUrl);

        Task<HttpResponseMessage> GetAsync(string apiUrl);

        Task<T> GetAsync<T>(string apiUrl) where T : class;

        Task<T> GetAllAsync<T>(string apiUrl) where T : class;

        Task<ResponseBase<object>> PostAsync(string apiUrl);

        Task<ResponseBase<object>> DeleteAsync(string apiUrl);

        Task<ResponseBase<object>> PutAsync<T>(string apiUrl);

        Task<PagedResponse<List<T>>> GetPagedResponseAsync<T>(string apiUrl);

        Task<ResponseBase<object>> PostBlobAsync(string apiUrl, byte[] bytes);

        Task<ResponseBase<object>> PostAsync(string apiUrl, string postObject);

        Task<ResponseBase<object>> PutAsync<T>(string apiUrl, object postObject);
    }
}
