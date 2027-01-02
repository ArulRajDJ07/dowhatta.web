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
            // Pages anyone may open before signing in (onboarding), from the anonymous public snapshot.
            services.AddScoped<Runtime.IPublicRuntime, Runtime.PublicRuntime>();
            var publicSeconds = int.TryParse(configuration["DoWhattaRuntime:PublicSnapshotCacheSeconds"], out var p) && p >= 0 ? p : 300;
            services.AddSingleton(new Runtime.PublicSnapshotCache { Lifetime = TimeSpan.FromSeconds(publicSeconds) });
            var check = int.TryParse(configuration["DoWhattaRuntime:SnapshotCheckSeconds"], out var c) && c >= 0 ? c : 120;
            services.AddSingleton(new Runtime.RuntimeSessionOptions { CheckInterval = TimeSpan.FromSeconds(check) });
            // Published snapshots are immutable and the same for every user: one server-wide copy per org/product.
            services.AddSingleton<Runtime.IRuntimeSnapshotCache, Runtime.RuntimeSnapshotCache>();
            // Opens /app pages (snapshot page + section data) as a Higgs page model.
            services.AddScoped<Runtime.IRuntimePageLoader, Runtime.RuntimePageLoader>();
            services.AddScoped<Runtime.IRuntimeItemActions, Runtime.RuntimeItemActions>();
            // 7.5: Save runs the page's OnSave steps and sends it as its saveConfigJson says.
            services.AddScoped<Runtime.IRuntimePageSaver, Runtime.RuntimePageSaver>();
            services.AddScoped<Runtime.IRuntimeFieldChanges, Runtime.RuntimeFieldChanges>();
            services.AddScoped<Runtime.IRuntimeSessionValues, Runtime.RuntimeSessionValues>();
            // 7.7: onboarding saves to the Platform API before sign-in, then signs in with the token it returns.
            services.AddScoped<Runtime.IRuntimePlatformApi, Runtime.RuntimePlatformApi>();
            services.AddScoped<Runtime.IRuntimeSignIn, Runtime.RuntimeSignIn>();
            // Sign in with a Google account (off until the Platform API has GoogleSignIn set).
            services.AddScoped<Runtime.IGoogleSignIn, Runtime.GoogleSignIn>();
            // 6.5: file fields upload to api/product/files and keep the fileId.
            services.AddScoped<Higgs.Blazor.Common.IHiggsFileUploader, Runtime.RuntimeFileUploader>();
            // Pictures of uploaded files (a photo on a card) are read back from the same endpoint.
            services.AddScoped<Higgs.Blazor.Common.IHiggsFileImages, Runtime.RuntimeFileImages>();
            // Name and picture of the signed-in user, for products whose header shows a profile picture.
            services.AddScoped<Runtime.IRuntimeProfile, Runtime.RuntimeProfile>();
            // The chat assistant (a product turns it on in its metadata; the API says whether it is on for this person).
            services.AddScoped<Runtime.IRuntimeChat, Runtime.RuntimeChat>();
            services.AddScoped<Runtime.IRuntimeChatLauncher, Runtime.RuntimeChatLauncher>();
            // Dates and times on pages are shown in this zone (an IANA or Windows id); India Standard Time by default.
            if (Runtime.RuntimeDisplayFormat.FindZone(configuration["DoWhattaRuntime:DisplayTimeZone"]) is { } zone)
                Runtime.RuntimeDisplayFormat.Zone = zone;
            // Hand-built pages each product has replaced with /app pages (DoWhattaRuntime:RetiredPages:<product>).
            services.AddSingleton<Runtime.RetiredPages>();
            return services;
        }
    }
}
