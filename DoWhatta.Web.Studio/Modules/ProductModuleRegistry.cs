using System.Reflection;
using ThemeProduct = Higgs.Blazor.Theme.Products;

namespace DoWhatta.Web.Studio.Modules;

/// <summary>
/// One product the web host can run: its code (ProductSettings:ProductVariant), the Razor assembly with its
/// pages, the default layout, the Higgs theme and the names used for the installed app.
/// </summary>
public sealed record ProductModule(
    string Code,
    string DisplayName,
    string ShortName,
    Type DefaultLayout,
    ThemeProduct Theme,
    bool HasOwnAssembly = true,
    string ThemeColor = ProductModule.DefaultThemeColor,
    string BackgroundColor = "#ffffff",
    string IconPath = ProductModule.DefaultIconPath,
    string IconType = "image/png",
    string IconSizes = "192x192 512x512",
    Type? AppLayout = null)
{
    /// <summary>Layout around metadata-driven pages (/app/...): the product's app chrome (header, menu).</summary>
    public Type RuntimeLayout => AppLayout ?? DefaultLayout;

    public const string DefaultThemeColor = "#667eea";
    public const string DefaultIconPath = "_content/Higgs.Blazor.Theme/img/theappstars-favicon.png";

    /// <summary>Assemblies the router and endpoint mapping must scan for this product's pages.</summary>
    public IReadOnlyList<Assembly> AdditionalAssemblies =>
        HasOwnAssembly ? new[] { DefaultLayout.Assembly } : Array.Empty<Assembly>();
}

/// <summary>
/// Registry of product modules keyed by product code. Adding a product (FieldNote, Apartments, ...) is one entry
/// here, instead of edits to the switches that used to live in Program.cs and Routes.razor.
/// </summary>
public static class ProductModuleRegistry
{
    /// <summary>Used when the product code is empty or unknown (same behaviour as the old switch default).</summary>
    public static readonly ProductModule Default = new(
        Code: "",
        DisplayName: "AppStars Platform",
        ShortName: "AppStars",
        DefaultLayout: typeof(DoWhatta.Web.Studio.Components.Layout.MainLayout),
        Theme: ThemeProduct.Joshbrains,
        HasOwnAssembly: false);

    private static readonly ProductModule[] Modules =
    {
        new("Joshbrains", "JoshBrains", "JoshBrains",
            typeof(DoWhatta.Web.Product.Layout.ProductMainLayout), ThemeProduct.Joshbrains),
        new("Storewings", "StoreWings", "StoreWings",
            typeof(DoWhatta.Web.Products.StoreWings.Layout.StorewingsMainLayout), ThemeProduct.Storewings),
        new("KonnetIn", "KonnetIN", "KonnetIN",
            typeof(DoWhatta.Web.Products.KonnetIN.Layout.KonnetINMainLayout), ThemeProduct.KonnetIn,
            ThemeColor: "#C8102E", BackgroundColor: "#FFF5F7",
            IconPath: "_content/DoWhatta.Web.Products.KonnetIN/img/konnet-app-icon.svg", IconType: "image/svg+xml", IconSizes: "any",
            AppLayout: typeof(DoWhatta.Web.Products.KonnetIN.Layout.KonnectINMaster)),
        new("Studio", "DoWhatta Studio", "Studio",
            typeof(DoWhatta.Web.Products.Studio.Layout.StudioLayout), ThemeProduct.appstudio),
        new("StudioMobile", "DoWhatta Studio Mobile", "Studio",
            typeof(DoWhatta.Web.Products.StudioMobile.Layout.StudioMobileMainLayout), ThemeProduct.KonnetIn,
            AppLayout: typeof(DoWhatta.Web.Products.StudioMobile.Layout.StudioMobileMaster)),
        // Apartments, Bewell and FieldNote are still empty Razor templates (no layout or pages yet) and the host
        // doesn't reference them. When one gets a layout: reference its project here and add one entry.
    };

    public static IReadOnlyList<ProductModule> All => Modules;

    /// <summary>The module for a product code (case-insensitive), or <see cref="Default"/>.</summary>
    public static ProductModule Resolve(string? code) =>
        string.IsNullOrWhiteSpace(code)
            ? Default
            : Modules.FirstOrDefault(m => string.Equals(m.Code, code.Trim(), StringComparison.OrdinalIgnoreCase)) ?? Default;
}
