using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.DataProvider
{
    /// <summary>
    /// One service that "Internal" data lookups may call, and the methods they may call on it.
    /// Register with <see cref="LookupProviderServiceCollectionExtensions.AddHiggsLookupProvider{TService}"/>.
    /// </summary>
    public sealed class LookupProviderRegistration
    {
        public LookupProviderRegistration(Type serviceType, IEnumerable<string> methodNames, string? alias = null)
        {
            ServiceType = serviceType ?? throw new ArgumentNullException(nameof(serviceType));
            Alias = string.IsNullOrWhiteSpace(alias) ? null : alias.Trim();
            MethodNames = new HashSet<string>(
                (methodNames ?? Enumerable.Empty<string>()).Where(m => !string.IsNullOrWhiteSpace(m)).Select(m => m.Trim()),
                StringComparer.OrdinalIgnoreCase);

            if (MethodNames.Count == 0)
                throw new ArgumentException(
                    $"At least one lookup method must be allowed for {serviceType.FullName}.", nameof(methodNames));

            foreach (var name in MethodNames)
            {
                if (LookupProviderRegistry.FindMethod(serviceType, name) == null)
                    throw new ArgumentException(
                        $"{serviceType.FullName} has no single public instance method named '{name}'.", nameof(methodNames));
            }
        }

        /// <summary>The type resolved from DI (usually the service interface).</summary>
        public Type ServiceType { get; }

        /// <summary>Optional short name that metadata can use instead of the type name.</summary>
        public string? Alias { get; }

        /// <summary>Method names that metadata may call on <see cref="ServiceType"/>.</summary>
        public IReadOnlySet<string> MethodNames { get; }
    }

    public interface ILookupProviderRegistry
    {
        /// <summary>
        /// Resolves a lookup's ServiceType and MethodName to an allowed service type and method.
        /// Returns false for anything that was not registered explicitly.
        /// </summary>
        bool TryResolve(string? serviceType, string? methodName, out Type? resolvedType, out MethodInfo? method);
    }

    /// <summary>
    /// Allowlist of services and methods that "Internal" data lookups can call.
    /// Lookup metadata (DataLookupJson) is data, so it can only pick from this list:
    /// it never names an arbitrary .NET type or method.
    /// </summary>
    public sealed class LookupProviderRegistry : ILookupProviderRegistry
    {
        private readonly IReadOnlyList<LookupProviderRegistration> _registrations;

        public LookupProviderRegistry(IEnumerable<LookupProviderRegistration> registrations)
        {
            _registrations = registrations.ToList();
        }

        public bool TryResolve(string? serviceType, string? methodName, out Type? resolvedType, out MethodInfo? method)
        {
            resolvedType = null;
            method = null;

            if (string.IsNullOrWhiteSpace(serviceType) || string.IsNullOrWhiteSpace(methodName))
                return false;

            // Accept "Namespace.Type, Assembly" as older metadata wrote it, but match only the type part.
            var typeName = serviceType.Split(',')[0].Trim();

            var matches = _registrations
                .Where(r =>
                    string.Equals(r.Alias, typeName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r.ServiceType.FullName, typeName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r.ServiceType.Name, typeName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Zero matches: not allowed. Several: a short name is ambiguous, so refuse rather than guess.
            if (matches.Count != 1)
                return false;

            var registration = matches[0];
            if (!registration.MethodNames.Contains(methodName.Trim()))
                return false;

            var found = FindMethod(registration.ServiceType, methodName.Trim());
            if (found == null)
                return false;

            resolvedType = registration.ServiceType;
            method = found;
            return true;
        }

        internal static MethodInfo? FindMethod(Type serviceType, string methodName)
        {
            var types = serviceType.IsInterface
                ? new[] { serviceType }.Concat(serviceType.GetInterfaces())
                : new[] { serviceType };

            var candidates = types
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                .Where(m =>
                    m.DeclaringType != typeof(object) &&
                    !m.IsSpecialName &&
                    !m.IsGenericMethodDefinition &&
                    string.Equals(m.Name, methodName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Overloads are refused: metadata cannot say which one it means.
            return candidates.Count == 1 ? candidates[0] : null;
        }
    }

    public static class LookupProviderServiceCollectionExtensions
    {
        /// <summary>
        /// Allows "Internal" data lookups to call the named methods on <typeparamref name="TService"/>.
        /// The service itself must also be registered in DI; lookups never create instances themselves.
        /// </summary>
        /// <example>
        /// services.AddScoped&lt;ICountryLookup, CountryLookup&gt;();
        /// services.AddHiggsLookupProvider&lt;ICountryLookup&gt;("countries", nameof(ICountryLookup.GetCountries));
        /// </example>
        public static IServiceCollection AddHiggsLookupProvider<TService>(
            this IServiceCollection services,
            string? alias,
            params string[] methodNames)
            where TService : class
        {
            services.TryAddSingleton<ILookupProviderRegistry, LookupProviderRegistry>();
            services.AddSingleton(new LookupProviderRegistration(typeof(TService), methodNames, alias));
            return services;
        }
    }
}
