using C365Connector.Web.Service.AdminService.Client;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Factories;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Provider;
using DoWhatta.Web.Platform.Service.Client;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.Web.Platform.Service.Extensions;
using DoWhatta.Web.Platform.Service.Settings;
using DoWhatta.Web.Platform.Service.Workflow.Providers;
using DoWhatta.Web.Platform.Service.Workflow.Services;
using DoWhatta.WorkflowEngine;
using Higgs.Blazor.Builder;
using Higgs.Blazor.Foundation.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DoWhatta.Web.Platform.Service.Extension;

public static class DoWhattaAPIExtensions
{
    public static IServiceCollection AddDoWhattaAPIClient<TServiceSettings>(this IServiceCollection services,
        IConfiguration configuration) where TServiceSettings : DoWhattaAPISetting
    {
        var _DoWhattaAPISetting = new DoWhattaAPISetting();
        configuration.GetSection("DoWhattaAPISetting").Bind(_DoWhattaAPISetting);

        services.Configure<TServiceSettings>(configuration.GetSection("DoWhattaAPISetting"));

        var serviceSettings = services.BuildServiceProvider().GetRequiredService<IOptions<TServiceSettings>>().Value;


        if (serviceSettings == null || string.IsNullOrWhiteSpace(serviceSettings.BaseUrl) ||
            serviceSettings?.ClientCredentials == null)
            throw new InvalidOperationException($"Missing configuration in {typeof(TServiceSettings).Name}");



        services
            .AddHttpClient<IDoWhattaAPIClient<TServiceSettings>, DoWhattaAPIClient<TServiceSettings>>();
        services.AddSingleton(_DoWhattaAPISetting);

        services.AddScoped<IEntitlementService, EntitlementService>();
        services.AddScoped<IExpressionEvaluator, RuleEvaluator>(); // 7.3: the one safe evaluator for rules and conditions
        services.AddScoped<IHiggsWorkflowEngine, HiggsWorkflowEngine>();
        services.AddScoped<IWorkflowDefinitionProvider, JsonWorkflowDefinitionProvider>();
        services.AddScoped<IPageWorkflowService, PageWorkflowService>();
        services.AddScoped<IWorkflowService, WorkflowService>();
        
        // Register workflow handlers (includes OnRenderHandler, CallApiHandler, SaveHandler, etc.)
        services.AddWorkflowHandlers();
        
        return services;
    }



}