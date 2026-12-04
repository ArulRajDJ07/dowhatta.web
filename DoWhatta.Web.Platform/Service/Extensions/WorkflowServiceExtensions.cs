using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.Web.Platform.Service.Workflow.Handlers;
using DoWhatta.Web.Platform.Service.Workflow.Services;
using DoWhatta.WorkflowEngine;
using Microsoft.Extensions.DependencyInjection;

namespace DoWhatta.Web.Platform.Service.Extensions
{
    public static class WorkflowServiceExtensions
    {
        /// <summary>
        /// Registers all workflow action handlers in the DI container.
        /// </summary>
        public static IServiceCollection AddWorkflowHandlers(this IServiceCollection services)
        {
            // Register all action handlers as scoped services
            // The workflow engine will resolve them by their Type property

            services.AddScoped<IActionHandler, CallApiHandler>();
            services.AddScoped<IActionHandler, SaveHandler>();
            services.AddScoped<IActionHandler, SaveWorkflowConfigHandler>();
            services.AddScoped<IActionHandler, BindOptionsHandler>();
            services.AddScoped<IActionHandler, OnRenderHandler>();
            services.AddScoped<IActionHandler, AddChildRenderHandler>();
            services.AddScoped<IActionHandler, CustomHandler>();
            
            // Add more handlers as needed:
            // services.AddScoped<IActionHandler, ValidatePageHandler>();
            // services.AddScoped<IActionHandler, SetValueHandler>();
            // services.AddScoped<IActionHandler, ShowMessageHandler>();

            return services;
        }
    }
}
