using Higgs.Blazor.Foundation.Common.ResponseModel;

namespace Higgs.Blazor.Foundation.Http
{
    public interface IHttpServiceClient
    {

        void SetToken(string token);

        Task<ResponseBase<T>> GetAllAsync<T>(string apiUrl) where T : class;
        Task<ResponseBase<T>> DeleteAsync<T>(string apiUrl) where T : class;

        Task<ResponseBase<T>> PostDataAsync<T>(string apiUrl, string? postObject = null, long? companyId = null, long? project = null) where T : class;

        Task<ResponseBase<T>> PutAsync<T>(string apiUrl, string postObject) where T : class;

    }
}
