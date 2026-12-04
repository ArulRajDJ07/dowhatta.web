using System.Reflection;
using System.Text.Json;
using Higgs.Blazor.Builder;
using Higgs.Blazor.Common;
using Microsoft.Extensions.DependencyInjection;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.DataProvider
{
    public class InternalLookupHandler : IHiggsDataLookupHandler
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public InternalLookupHandler(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public bool CanHandle(DataLookupDefinition lookup)
            => string.IsNullOrWhiteSpace(lookup.Mode)
               || lookup.Mode.Equals("Internal", StringComparison.OrdinalIgnoreCase);

        public async Task<IEnumerable<HiggsDataTemplate>> HandleAsync(
            HiggsField field,
            DataLookupDefinition lookup,
            string? search = null)
        {
            if (field == null)
                return Enumerable.Empty<HiggsDataTemplate>();

            try
            {
                var serviceType = ResolveType(lookup.ServiceType);
                if (serviceType == null)
                {
                    Console.WriteLine($"[InternalLookup] Could not resolve service type {lookup.ServiceType}");
                    return Enumerable.Empty<HiggsDataTemplate>();
                }

                using var scope = _scopeFactory.CreateScope();
                var provider = scope.ServiceProvider;

                var service =
                    ResolveServiceInstance(provider, serviceType)
                    ?? CreateInstance(provider, serviceType);

                if (service == null)
                {
                    Console.WriteLine($"[InternalLookup] Unable to create service {serviceType.FullName}");
                    return Enumerable.Empty<HiggsDataTemplate>();
                }

                var method = service.GetType().GetMethod(
                    lookup.MethodName!,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);

                if (method == null)
                {
                    Console.WriteLine($"[InternalLookup] Method not found: {lookup.MethodName}");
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
                Console.WriteLine($"[InternalLookup Error] {ex}");
                return Enumerable.Empty<HiggsDataTemplate>();
            }
        }

        // -----------------------------------------------------------------
        // 🔍 Type Resolution
        // -----------------------------------------------------------------
        private static Type? ResolveType(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return null;

            var typeName = fullName.Split(',')[0].Trim();

            return AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(SafeGetTypes)
                .FirstOrDefault(t =>
                    t.FullName?.Equals(typeName, StringComparison.OrdinalIgnoreCase) == true ||
                    t.Name.Equals(typeName.Split('.').Last(), StringComparison.OrdinalIgnoreCase));
        }

        private static IEnumerable<Type> SafeGetTypes(Assembly asm)
        {
            try { return asm.GetTypes(); }
            catch { return Array.Empty<Type>(); }
        }

        // -----------------------------------------------------------------
        // 🔧 Resolve Service via DI
        // -----------------------------------------------------------------
        private static object? ResolveServiceInstance(IServiceProvider provider, Type serviceType)
        {
            try
            {
                var svc = provider.GetService(serviceType);
                if (svc != null)
                    return svc;

                return provider.GetServices<object>()
                    .FirstOrDefault(s =>
                        s.GetType().GetInterfaces().Any(i =>
                            i == serviceType ||
                            i.FullName == serviceType.FullName ||
                            i.Name == serviceType.Name));
            }
            catch
            {
                return null;
            }
        }

        // -----------------------------------------------------------------
        // 🏗 Create Instance (fallback)
        // -----------------------------------------------------------------
        private static object? CreateInstance(IServiceProvider provider, Type serviceType)
        {
            try
            {
                if (serviceType.IsInterface)
                {
                    var implType = AppDomain.CurrentDomain.GetAssemblies()
                        .SelectMany(SafeGetTypes)
                        .FirstOrDefault(t =>
                            serviceType.IsAssignableFrom(t) &&
                            !t.IsInterface &&
                            !t.IsAbstract);

                    if (implType != null)
                        serviceType = implType;
                }

                var ctor = serviceType.GetConstructors()
                    .OrderByDescending(c => c.GetParameters().Length)
                    .FirstOrDefault();

                if (ctor == null)
                    return Activator.CreateInstance(serviceType);

                var args = ctor.GetParameters()
                    .Select(p => provider.GetService(p.ParameterType) ?? GetDefault(p.ParameterType))
                    .ToArray();

                return Activator.CreateInstance(serviceType, args);
            }
            catch
            {
                return null;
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
