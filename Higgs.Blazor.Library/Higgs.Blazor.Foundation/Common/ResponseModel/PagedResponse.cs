using System;
namespace Higgs.Blazor.Foundation.Common.ResponseModel
{
    public class PagedResponse<T> : ResponseBase<T> where T : class
    {
        public int CurrentPage { get; set; }

        public int TotalPages { get; set; }

        public int PageSize { get; set; }

        public int TotalCount { get; set; }

        public bool HasPrevious => CurrentPage > 1;

        public bool HasNext => CurrentPage < TotalPages;
    }
}
