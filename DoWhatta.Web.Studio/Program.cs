using DoWhatta.Web.Studio.Components;
using DoWhatta.Web.Platform.Service.Extension;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Extenstions;
using DoWhatta.Web.Platform.Service.Settings;
using DoWhatta.Web.Products.Studio.Core.Interface;
using DoWhatta.Web.Products.Studio.Core.Services;
using Higgs.Blazor.Components.Platform.Basic;
using Higgs.Blazor.Foundation.Services;
using Higgs.Blazor.Foundation.Extension;
using Higgs.Blazor.Theme;
using DoWhatta.Web.Studio.Middleware;
using DoWhatta.Web.Studio.Extensions;
using DoWhatta.Web.Platform.Service.Entitlement;
using Microsoft.Extensions.Options;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using DoWhatta.Web.Products.KonnetIN.Core.Feature.Apartments;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add controllers for dynamic manifest endpoint
builder.Services.AddControllers();

// Register platform services
builder.Services.AddPlatformServices(builder.Configuration);
builder.Services.AddDoWhattaAPIClient<DoWhattaAPISetting>(builder.Configuration);
builder.Services.AddHiggsBlazorBuilder(builder.Configuration);
builder.Services.AddScoped<HiggsAppStateService>();

// Configure ProductSettings from appsettings.json
var productSettings = builder.Configuration.GetSection("ProductSettings").Get<ProductSettings>();
builder.Services.AddSingleton(productSettings ?? new ProductSettings());

// License key (LicenseManagement:LicenseKey) -> organization and product, checked at start-up below
builder.Services.AddLicenseValidation(builder.Configuration);
builder.Services.AddHostedService<DoWhatta.Web.Studio.Services.LicenseRecheckService>();

// Product module (pages assembly, default layout, Higgs theme) from the product code
var productModule = DoWhatta.Web.Studio.Modules.ProductModuleRegistry.Resolve(productSettings?.ProductVariant,
    builder.Configuration.GetValue<bool>("ProductSettings:RuntimeFromSnapshot"));
// appsettings.json carries the KonnetIn title and description. Another product (Studio, FieldNote, ...) run from the same
// file must show its own name, not "KonnetIn - AppStars Platform" in the tab and the sign-in page.
if (productSettings != null && !string.IsNullOrEmpty(productModule.Code) &&
    !string.Equals(productModule.Code, "KonnetIn", StringComparison.OrdinalIgnoreCase) &&
    (productSettings.Title?.Contains("KonnetIn", StringComparison.OrdinalIgnoreCase) ?? false))
{
    productSettings.Title = $"{productModule.DisplayName} - AppStars Platform";
    productSettings.Description = $"{productModule.DisplayName} | Build custom AI-powered apps rapidly without complex coding.";
}
builder.Services.AddSingleton(productModule);
// A product made only of published pages signs people in from its public pages (no sign-in page of its own).
builder.Services.AddSingleton(new DoWhatta.Web.Platform.Service.Runtime.RuntimeSignInOptions { SignInFromPublicPages = !productModule.HasOwnAssembly && !string.IsNullOrEmpty(productModule.Code), SignInPath = productModule.SignInPath });
builder.Services.AddScoped<ThemeService>(sp => new ThemeService { Product = productModule.Theme });

builder.Services.AddScoped<IStudio, StudioServices>();
// Design by AI chat: the Platform API's design-chat endpoints. DesignChat:UseStandIn=true plays a scripted conversation instead (no API needed).
if (builder.Configuration.GetValue<bool>("DesignChat:UseStandIn"))
    builder.Services.AddScoped<DoWhatta.Web.Platform.Service.DesignChat.IDesignChatClient, DoWhatta.Web.Platform.Service.DesignChat.StandInDesignChatClient>();
else
    builder.Services.AddScoped<DoWhatta.Web.Platform.Service.DesignChat.IDesignChatClient, DoWhatta.Web.Platform.Service.DesignChat.HttpDesignChatClient>();
builder.Services.AddScoped<DoWhatta.Web.Platform.Service.Roles.StudioRolesClient>();
builder.Services.AddScoped<DoWhatta.Web.Platform.Service.Menus.StudioMenusClient>();
builder.Services.AddScoped<DoWhatta.Web.Platform.Service.Builder.QuickAddClient>();
builder.Services.AddScoped<DoWhatta.Web.Platform.Service.Builder.NodePropertiesClient>();
builder.Services.AddScoped<LayoutManagerService>();
builder.Services.AddScoped<INavigationCacheService, NavigationCacheService>();

// One Product API client for every product: token, org/product, correlation id, ProblemDetails errors
DoWhatta.Web.Platform.Service.ProductApi.ProductApiExtensions.AddProductApiClient(builder.Services, builder.Configuration);

// Errors and traces to Application Insights, only when a connection string is configured
// (APPLICATIONINSIGHTS_CONNECTION_STRING or ApplicationInsights__ConnectionString). Product API calls carry
// the same trace id as X-Correlation-Id, so a web error and the API call behind it line up.
var telemetryConnection = DoWhatta.Web.Platform.Service.Settings.TelemetrySettings.ConnectionString(builder.Configuration);
if (telemetryConnection != null)
    builder.Services.AddOpenTelemetry().UseAzureMonitor(options => options.ConnectionString = telemetryConnection);

// Register KonnectIN services
builder.Services.AddScoped<IApartmentService, ApartmentService>();

var app = builder.Build();

// ============================================
// Phase 1: License Validation on Startup
// ============================================
// No key configured: warns and keeps ProductSettings ids. Key rejected or never confirmed: the app still starts,
// but LicenseGateMiddleware (below) answers every request with a License problem page until a re-check passes.
await app.ValidateLicenseAsync();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// License problem page while the license is blocked (before anything else serves the app)
app.UseMiddleware<LicenseGateMiddleware>();

// Use dynamic manifest middleware BEFORE static files
app.UseMiddleware<DynamicManifestMiddleware>();

app.UseAntiforgery();

// Map controllers FIRST for dynamic manifest endpoint
app.MapControllers();

app.MapStaticAssets();

// Serve static files (service worker, etc.)
// DynamicManifestMiddleware intercepts /manifest.json before this
app.UseStaticFiles();

// Register Razor components with product-specific assembly
var razorComponentsBuilder = app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add the product module's page assembly (see ProductModuleRegistry)
if (productModule.AdditionalAssemblies.Count > 0)
    razorComponentsBuilder.AddAdditionalAssemblies(productModule.AdditionalAssemblies.ToArray());

// Without a project of its own a product has no page at "/": its app (and its public sign-in pages) is at /app.
if (!productModule.HasOwnAssembly && !string.IsNullOrEmpty(productModule.Code))
    app.MapGet("/", () => Results.Redirect("/app"));

app.Run();
