using C365Connector.Web.Service.AdminService.Client;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.DataProvider;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Factories;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Mapper;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Provider;
using DoWhatta.Web.Platform.Service.Client;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.Web.Platform.Service.Settings;
using Higgs.Blazor.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.Extenstions;

public static class HiggsBlazorExtension
{
    
    public static IServiceCollection AddHiggsBlazorBuilder(this IServiceCollection services,
       IConfiguration configuration)
    {
      
        services.AddScoped<IHiggsDataDispatcher, HiggsDataDispatcher>();
        // Internal lookups may only call services registered with AddHiggsLookupProvider<T>().
        services.TryAddSingleton<ILookupProviderRegistry, LookupProviderRegistry>();
        services.AddScoped<IHiggsDataLookupHandler, InternalLookupHandler>();
        services.AddScoped<IHiggsDataLookupHandler, ExternalLookupHandler>();

        services.AddScoped<IHiggsPageControlDataFactory, WizardPageControlDataFactory>();
        services.AddScoped<IHiggsPageControlDataFactory, ListingPageControlFactory>();
        services.AddScoped<IHiggsPageControlDataFactory, LandingPageControlDataFactory>();
        services.AddScoped<IHiggsPageControlDataFactoryProvider, HiggsPageControlDataFactoryProvider>();
        return services;
    }
}
