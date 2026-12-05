using System.Reflection;
using System.Text.Json;
using Higgs.Blazor.Builder;
using Higgs.Blazor.Common;
using Microsoft.Extensions.Logging;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.DataProvider
{
    /// <summary>
    /// Handles "Internal" data lookups by calling a method on a registered service.
    /// Only services and methods registered with AddHiggsLookupProvider can be called;
    /// lookup metadata can never name an arbitrary type or create instances.
    /// </summary>
    public class InternalLookupHandler : IHiggsDataLookupHandler
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILookupProviderRegistry _registry;
        private readonly ILogger<InternalLookupHandler> _logger;

        public InternalLookupHandler(
            IServiceProvider serviceProvider,
            ILookupProviderRegistry registry,
            ILogger<InternalLookupHandler> logger)
        {
            // This handler is scoped, so this provider is the caller's own scope
            // (in Blazor Server, the user's circuit), not a fresh detached scope.
            _serviceProvider = serviceProvider;
            _registry = registry;
            _logger = logger;
        }

        public bool CanHandle(DataLookupDefinition lookup)
            => string.IsNullOrWhiteSpace(lookup.Mode)
               || lookup.Mode.Equals("Internal", StringComparison.OrdinalIgnoreCase);

        public async Task<IEnumerable<HiggsDataTemplate>> HandleAsync(
            HiggsField field,
            DataLookupDefinition lookup,
            string? search = null)
        {
            if (field == null || lookup == null)
                return Enumerable.Empty<HiggsDataTemplate>();

            if (!_registry.TryResolve(lookup.ServiceType, lookup.MethodName, out var serviceType, out var method)
                || serviceType == null || method == null)
            {
                _logger.LogWarning(
                    "Internal lookup refused for field {FieldName}: {ServiceType}.{MethodName} is not a registered lookup provider method.",
                    field.FieldName, lookup.ServiceType, lookup.MethodName);
                return Enumerable.Empty<HiggsDataTemplate>();
            }

            try
            {
                var service = _serviceProvider.GetService(serviceType);
                if (service == null)
                {
                    _logger.LogWarning(
                        "Internal lookup provider {ServiceType} is allowed but not registered in DI.",
                        serviceType.FullName);
                    return Enumerable.Empty<HiggsDataTemplate>();
                }

                var args = PrepareArguments(method, lookup, field, search);
                var result = method.Invoke(service, args.ToArray());

                if (result is Task task)
                {
                    await task.ConfigureAwait(false);
                    result = task.GetType().GetProperty("Result")?.GetValue(task);
                }

                return Normalize(result, lookup);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Internal lookup {ServiceType}.{MethodName} failed for field {FieldName}.",
                    serviceType.FullName, method.Name, field.FieldName);
                return Enumerable.Empty<HiggsDataTemplate>();
            }
        }

        // -----------------------------------------------------------------
        // ⚙ Argument Preparation
        // -----------------------------------------------------------------
        private static List<object?> PrepareArguments(
            MethodInfo method,
            DataLookupDefinition lookup,
            HiggsField field,
            string? search)
        {
            var args = new List<object?>();

            foreach (var p in method.GetParameters())
            {
                object? value = null;

                if (p.Name?.Equals("search", StringComparison.OrdinalIgnoreCase) == true)
                {
                    value = search ?? string.Empty;
                }
                else if (lookup.Parameters != null &&
                         lookup.Parameters.TryGetValue(p.Name!, out var raw))
                {
                    var strVal = raw?.ToString()?.Trim();

                    if (!string.IsNullOrEmpty(strVal) &&
                        strVal.StartsWith("{") &&
                        strVal.EndsWith("}"))
                    {
                        var key = strVal.Trim('{', '}');

                        var prop = field.GetType().GetProperty(
                            key,
                            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

                        var val = prop?.GetValue(field);

                        if (val == null)
                        {
                            var ctx = field.GetType().GetProperty("DataContext")?.GetValue(field);
                            val = ctx?.GetType().GetProperty(
                                key,
                                BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
                                ?.GetValue(ctx);
                        }

                        value = ConvertStrict(val, p.ParameterType);
                    }
                    else
                    {
                        value = ConvertStrict(strVal, p.ParameterType);
                    }
                }

                args.Add(value ?? GetDefault(p.ParameterType));
            }

            return args;
        }

        private static object? ConvertStrict(object? input, Type targetType)
        {
            if (input == null) return GetDefault(targetType);

            var baseType = Nullable.GetUnderlyingType(targetType) ?? targetType;
            var str = input.ToString()?.Trim() ?? string.Empty;

            try
            {
                if (baseType == typeof(string)) return str;
                if (baseType == typeof(int)) return int.TryParse(str, out var i) ? i : 0;
                if (baseType == typeof(long)) return long.TryParse(str, out var l) ? l : 0L;
                if (baseType == typeof(decimal)) return decimal.TryParse(str, out var d) ? d : 0m;
                if (baseType == typeof(double)) return double.TryParse(str, out var dbl) ? dbl : 0d;
                if (baseType == typeof(float)) return float.TryParse(str, out var f) ? f : 0f;
                if (baseType == typeof(bool)) return str == "1" || str.Equals("true", StringComparison.OrdinalIgnoreCase);
                if (baseType == typeof(Guid)) return Guid.TryParse(str, out var g) ? g : Guid.Empty;
                if (baseType.IsEnum) return Enum.Parse(baseType, str, true);

                return Convert.ChangeType(input, baseType);
            }
            catch
            {
                return GetDefault(baseType);
            }
        }

        private static object? GetDefault(Type t)
            => t.IsValueType ? Activator.CreateInstance(t) : null;

        // -----------------------------------------------------------------
        // 🔄 Normalize Output
        // -----------------------------------------------------------------
        private static IEnumerable<HiggsDataTemplate> Normalize(
            object? result,
            DataLookupDefinition lookup)
        {
            if (result is null)
                return Enumerable.Empty<HiggsDataTemplate>();

            if (result is IEnumerable<HiggsDataTemplate> templates)
                return templates;

            if (result is IEnumerable<object> list)
            {
                var keyName = lookup.KeyField ?? "Id";
                var valueName = lookup.ValueField ?? "Value";
                var displayName = lookup.DisplayField ?? valueName;

                var output = new List<HiggsDataTemplate>();

                foreach (var x in list)
                {
                    var type = x.GetType();

                    var key = type.GetProperty(keyName, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance)
                        ?.GetValue(x)?.ToString();

                    var value = type.GetProperty(valueName, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance)
                        ?.GetValue(x)?.ToString();

                    var name = type.GetProperty(displayName, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance)
                        ?.GetValue(x)?.ToString() ?? value;

                    output.Add(new HiggsDataTemplate
                    {
                        Key = key,
                        Value = value,
                        Name = name
                    });
                }

                return output;
            }

            return Enumerable.Empty<HiggsDataTemplate>();
        }
    }
}
