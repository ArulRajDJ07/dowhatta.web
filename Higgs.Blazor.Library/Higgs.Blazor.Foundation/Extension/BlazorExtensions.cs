using System;
using Microsoft.AspNetCore.Components;
using System.Collections.Specialized;
using System.Web;

namespace Higgs.Blazor.Foundation.Extension
{
    public static class BlazorExtensions
    {
        public static string GetQueryParameter(this NavigationManager manager, string parameterName)
        {
            var uri = manager.ToAbsoluteUri(manager.Uri);
            NameValueCollection queryParams = HttpUtility.ParseQueryString(uri.Query);
            if (queryParams.AllKeys.Contains(parameterName))
                return queryParams[parameterName];
            else
                return string.Empty;
        }
    }


}


