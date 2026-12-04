using System;
using System.Net;

namespace Higgs.Blazor.Foundation.Common.ResponseModel
{
    public class APIErrorResponse
    {
        public string Message { get; set; }
        public HttpStatusCode Code { get; set; }
    }
}

