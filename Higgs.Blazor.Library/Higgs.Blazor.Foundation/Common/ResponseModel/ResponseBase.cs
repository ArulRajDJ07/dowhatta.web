using System;
using Higgs.Blazor.Foundation.Extension;

namespace Higgs.Blazor.Foundation.Common.ResponseModel
{
    /// <summary>
    /// Response Base Object - class object returned all API model calls
    /// </summary>  
    [Serializable]
    public class ResponseBase<T> where T : class
    {
        public ResponseBase()
        {

        }

        public bool IsSuccessful { get; set; }

        public int ResponseCode { get; set; }

        public ApiErrorMessage? ErrorMessage { get; set; }
        public string ContentString { get; set; }


        public T Data { get; set; }

        public string? ToError()
        {
            return ErrorMessage?.Message;
        }
    }
    public class ApiErrorMessage
    {
        public string Code { get; set; }

        public string Message { get; set; }

        public IDictionary<string, object> Details { get; set; }
        public IDictionary<string, object> Errors { get; set; }
    }
}