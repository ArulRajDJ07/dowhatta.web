using System;
namespace Higgs.Blazor.Foundation.Constants.Api
{
    public static class Query
    {
        public static readonly string Identifier = "?";

        public static class Parameters
        {
            public static readonly string Symbol = "?";

            public static readonly string OrderBy = "OrderBy=";

            public static readonly string AmpersAndSymbol = "&";

            public static readonly string PageSize = "PageSize=";

            public static readonly string PageNumber = "PageNumber=";

            public static readonly string CreatedAfter = "CreatedAfter=";

            public static readonly string IncludeDeleted = "IncludeDeleted=";

            public static readonly string Data = "data=";

        }
    }
}

