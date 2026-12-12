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

// Configure ThemeService with ProductVariant from configuration
var productVariant = builder.Configuration["ProductSettings:ProductVariant"];
builder.Services.AddScoped<ThemeService>(sp =>
{
    var themeService = new ThemeService();
    themeService.Product = productVariant switch
    {
        "Joshbrains" => Products.Joshbrains,
        "Storewings" => Products.Storewings,
        "KonnetIn" => Products.KonnetIn,
        "Studio" => Products.appstudio,
        "StudioMobile" => Products.KonnetIn,
        _ => Products.Joshbrains
    };
    return themeService;
});

builder.Services.AddScoped<IStudio, StudioServices>();
builder.Services.AddScoped<LayoutManagerService>();
builder.Services.AddScoped<INavigationCacheService, NavigationCacheService>();

// Register KonnectIN services
builder.Services.AddScoped<IApartmentService, ApartmentService>();
builder.Services.AddScoped<DoWhatta.Web.Products.KonnetIN.Core.Runtime.IRuntimeService, DoWhatta.Web.Products.KonnetIN.Core.Runtime.RuntimeService>();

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

// Add product-specific assembly based on configuration
switch (productVariant)
{
    case "Joshbrains":
        razorComponentsBuilder.AddAdditionalAssemblies(
            typeof(DoWhatta.Web.Product.Layout.ProductMainLayout).Assembly);
        break;
    case "Storewings":
        razorComponentsBuilder.AddAdditionalAssemblies(
            typeof(DoWhatta.Web.Products.StoreWings.Layout.StorewingsMainLayout).Assembly);
        break;
    case "KonnetIn":
        razorComponentsBuilder.AddAdditionalAssemblies(
            typeof(DoWhatta.Web.Products.KonnetIN.Layout.KonnetINMainLayout).Assembly);
        break;
    case "Studio":
        razorComponentsBuilder.AddAdditionalAssemblies(
            typeof(DoWhatta.Web.Products.Studio.Layout.StudioLayout).Assembly);
        break;
    case "StudioMobile":
        razorComponentsBuilder.AddAdditionalAssemblies(
            typeof(DoWhatta.Web.Products.StudioMobile.Layout.StudioMobileMainLayout).Assembly);
        break;
}

app.Run();
