using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Common
{
    public static class ReflectionExtensions
    {
        public static string GetValue<T>(this T obj, string propertyPath)
        {
            if (obj == null || string.IsNullOrWhiteSpace(propertyPath))
                return string.Empty;

            object? current = obj;
            Type currentType = typeof(T);

            foreach (var part in propertyPath.Split('.'))
            {
                PropertyInfo? prop = currentType.GetProperty(part,
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

                if (prop == null)
                    return string.Empty;

                current = prop.GetValue(current);
                if (current == null)
                    return string.Empty;

                currentType = current.GetType();
            }

            return current?.ToString() ?? string.Empty;
        }
    }
}
