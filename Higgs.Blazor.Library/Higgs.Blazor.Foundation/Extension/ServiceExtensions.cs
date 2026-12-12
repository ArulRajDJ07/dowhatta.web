using System;
using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Communication.Device;
using Higgs.Blazor.Foundation.Http;
using Higgs.Blazor.Foundation.Http.policies;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Foundation.Session.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Higgs.Blazor.Foundation.Extension
{
    public interface IRenderModeService
    {
        Microsoft.AspNetCore.Components.IComponentRenderMode? GetRenderMode();
        bool IsInteractiveServerEnabled { get; }
    }

    public class RenderModeService : IRenderModeService
    {
        private readonly bool _isInteractiveServerEnabled;
        private static bool _isWebAssembly;

        public RenderModeService(bool isInteractiveServerEnabled)
        {
            _isInteractiveServerEnabled = isInteractiveServerEnabled;
        }

        public bool IsInteractiveServerEnabled => _isInteractiveServerEnabled;

        public Microsoft.AspNetCore.Components.IComponentRenderMode? GetRenderMode()
        {
            if (_isInteractiveServerEnabled)
            {
                return Microsoft.AspNetCore.Components.Web.RenderMode.InteractiveServer;
            }
            else if (_isWebAssembly)
            {
                return Microsoft.AspNetCore.Components.Web.RenderMode.InteractiveWebAssembly;
            }
            return null;
        }

        public static Microsoft.AspNetCore.Components.IComponentRenderMode? ConfiguredRenderMode { get; set; }

        internal static void SetWebAssemblyMode(bool isWebAssembly)
        {
            _isWebAssembly = isWebAssembly;
        }
    }

    public static class ServiceExtensions
    {
        public static void AddPlatformServices(this IServiceCollection services, IConfiguration configuration = null)
        {
            // Detect if we're running in WebAssembly
            var isWebAssembly = System.Runtime.InteropServices.RuntimeInformation.OSDescription.Contains("Browser");

            // Register hosting type detector
            services.AddSingleton<IHostingTypeDetector, HostingTypeDetector>();

            // Register RenderModeService based on configuration
            var enableInteractiveServer = configuration?.GetValue<bool>("RenderMode:EnableInteractiveServer") ?? false;
            services.AddScoped<IRenderModeService>(sp => new RenderModeService(enableInteractiveServer));

            // "SessionStorage" settings: RememberDays (Server), RefreshMarginSeconds (all)
            var sessionOptions = new SessionStorageOptions();
            configuration?.GetSection("SessionStorage").Bind(sessionOptions);
            services.AddSingleton(sessionOptions);

            // Register appropriate storage provider based on hosting type
            if (isWebAssembly)
            {
                // For WebAssembly, use localStorage via JS Interop
                services.AddScoped<IStorageProvider, WebAssemblyStorageProvider>();
            }
            else
            {
                // For Blazor Web/Server: the sign-in is kept across tabs and browser restarts (encrypted
                // localStorage, expires after SessionStorage:RememberDays without use; 0 = per tab as before).
                // Other keys stay in sessionStorage.
                services.AddDataProtection();
                services.TryAddScoped<Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage.ProtectedLocalStorage>();
                services.AddScoped<IStorageProvider, DurableSessionStorageProvider>();
            }

            services.AddScoped<BrowserStorage>();
            services.AddScoped<IBrowserService, BrowserService>();
            services.AddSingleton<IApiRetryPolicy, ApiRetryPolicy>();
            services.AddScoped<IDoWhattaContextService, DoWhattaContextService>();
            services.AddScoped<IUserAgentService, UserAgentService>();
            services.AddScoped<IHttpServiceClient, HttpServiceClient>();
            services.AddScoped<ISessionTokenRefresher, SessionTokenRefresher>();
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<Higgs.Blazor.Foundation.Authentication.SignIn.ISignInService, Higgs.Blazor.Foundation.Authentication.SignIn.SignInService>();
            services.AddScoped<Higgs.Blazor.Foundation.Authentication.SignIn.ISignOutService, Higgs.Blazor.Foundation.Authentication.SignIn.SignOutService>();

            // Set static properties for use in @rendermode directive
            RenderModeService.SetWebAssemblyMode(isWebAssembly);

            if (enableInteractiveServer)
            {
                RenderModeService.ConfiguredRenderMode = Microsoft.AspNetCore.Components.Web.RenderMode.InteractiveServer;
            }
            else if (isWebAssembly)
            {
                RenderModeService.ConfiguredRenderMode = Microsoft.AspNetCore.Components.Web.RenderMode.InteractiveWebAssembly;
            }
            else
            {
                RenderModeService.ConfiguredRenderMode = null;
            }
        }
    }
}

