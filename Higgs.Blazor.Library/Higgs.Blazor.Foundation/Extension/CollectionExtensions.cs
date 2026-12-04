using System;
namespace Higgs.Blazor.Foundation.Extension
{
    public static class CollectionExtensions
    {
        public static bool IsNullOrEmpty<T>(this IEnumerable<T> enumerable)
        {
            if (enumerable == null)
                return true;
            if (!enumerable.Any())
                return true;

            return false;
        }
    }
}

