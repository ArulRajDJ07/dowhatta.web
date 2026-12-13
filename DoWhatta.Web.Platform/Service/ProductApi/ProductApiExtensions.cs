using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DoWhatta.Web.Platform.Service.ProductApi
{
    public static class ProductApiExtensions
    {
        /// <summary>
        /// Registers the shared Product API client (IProductApiClient) for every product.
        /// Base address: DoWhattaRuntime:ProductApiBaseUrl. Timeout: DoWhattaRuntime:ProductApiTimeoutSeconds (default 30).
        /// </summary>
        public static IServiceCollection AddProductApiClient(this IServiceCollection services, IConfiguration configuration)
        {
            var baseUrl = configuration["DoWhattaRuntime:ProductApiBaseUrl"];
            var timeout = int.TryParse(configuration["DoWhattaRuntime:ProductApiTimeoutSeconds"], out var s) && s > 0 ? s : 30;

            services.AddTransient<CorrelationIdHandler>();
            services.AddHttpClient(ProductApiClient.HttpClientName, client =>
                {
                    if (!string.IsNullOrWhiteSpace(baseUrl))
                        client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
                    client.Timeout = TimeSpan.FromSeconds(timeout);
                })
                .AddHttpMessageHandler<CorrelationIdHandler>();
            services.AddScoped<IProductApiClient, ProductApiClient>();
            // One runtime session (context + snapshot, loaded once per sign-in) per circuit, for every product.
            services.AddScoped<Runtime.IRuntimeSession, Runtime.RuntimeSession>();
            var check = int.TryParse(configuration["DoWhattaRuntime:SnapshotCheckSeconds"], out var c) && c >= 0 ? c : 120;
            services.AddSingleton(new Runtime.RuntimeSessionOptions { CheckInterval = TimeSpan.FromSeconds(check) });
            // Published snapshots are immutable and the same for every user: one server-wide copy per org/product.
            services.AddSingleton<Runtime.IRuntimeSnapshotCache, Runtime.RuntimeSnapshotCache>();
            return services;
        }
    }
}
