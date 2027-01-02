using System.Reflection;
using ThemeProduct = Higgs.Blazor.Theme.Products;

namespace DoWhatta.Web.Studio.Modules;

/// <summary>
/// One product the web host can run: its code (ProductSettings:ProductVariant), the Razor assembly with its
/// pages, the default layout, the Higgs theme and the names used for the installed app.
/// A product made only of published pages needs no project of its own: <see cref="HasOwnAssembly"/> false and
/// the shared app shell (<see cref="ProductModuleRegistry.RuntimeLayout"/>) as its layout; the brand fields below
/// (accent, header logo, header style) are its theme on top of the Higgs one.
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
    string? Accent = null,
    string? HeaderLogo = null,
    Higgs.Blazor.Product MobileStyle = Higgs.Blazor.Product.Konnect,
    string? RetiredPages = null,
    string? Stylesheet = null,
    bool DesktopSideMenu = false,
    bool DesktopTopBar = false,
    bool ProfileAvatar = false,
    bool InnerHeaderLogo = false,
    bool FooterLabels = true,
    bool FullSideMenu = false,
    string? SignInPath = null)
{
    public const string DefaultThemeColor = "#667eea";
    public const string DefaultIconPath = "_content/Higgs.Blazor.Theme/img/theappstars-favicon.png";

    /// <summary>Assemblies the router and endpoint mapping must scan for this product's pages.</summary>
    public IReadOnlyList<Assembly> AdditionalAssemblies =>
        HasOwnAssembly ? new[] { DefaultLayout.Assembly } : Array.Empty<Assembly>();

    /// <summary>Buttons and highlights on published pages: <see cref="Accent"/>, else the installed app's theme colour.</summary>
    public string AccentColor => string.IsNullOrWhiteSpace(Accent) ? ThemeColor : Accent;

    /// <summary>
    /// The product's own look for published pages (colours, fonts, cards, badges), a stylesheet from its project such as
    /// "_content/DoWhatta.Web.Products.KonnetIN/css/konnet-app.css"; null keeps the shared look. Loaded after the theme.
    /// </summary>
    public string? StylesheetUrl => string.IsNullOrWhiteSpace(Stylesheet) ? null : "/" + Stylesheet.Trim().TrimStart('/');

    // DesktopSideMenu: on a wide screen (1024px and up) the menu stays open down the left side (HiggsSideRail) instead
    // of the footer bar. Off unless the product turns it on, so other products look as before; phones never change.
    // DesktopTopBar: on a wide screen a bar across the top (the first menu links, bell, the person's picture with a sign-out
    // menu) takes the place of the phone-style header. ProfileAvatar: the header's account button shows the person's picture
    // (GET api/product/profile/me) or their initials. InnerHeaderLogo: on inner pages the phone header keeps the logo, bell and
    // picture next to the back arrow and the page shows its own title. All three are off unless the product turns them on.
    // FullSideMenu: the side menu lists every entry of the person's menu under its categories, including those that are also in the
    // footer bar (the default leaves those out, so the side menu holds only the rest).
    // FooterLabels: the footer bar shows each item's name under its icon (the default, as before); false shows the icons alone,
    // with the names kept for screen readers and as tooltips.

    /// <summary>The product's key under DoWhattaRuntime:RetiredPages (its code unless set).</summary>
    public string RetiredPagesKey => string.IsNullOrWhiteSpace(RetiredPages) ? Code : RetiredPages;

    /// <summary>
    /// The logo in the app header: <see cref="HeaderLogo"/> (a path under the Higgs theme, or one from the site root
    /// such as "_content/..."), else the app icon, so a product never shows another product's logo.
    /// </summary>
    public string HeaderLogoUrl(Higgs.Blazor.Theme.ThemeService theme)
    {
        var logo = string.IsNullOrWhiteSpace(HeaderLogo) ? null : HeaderLogo.Trim();
        if (logo == null) return "/" + IconPath.TrimStart('/');
        return logo.StartsWith("/") || logo.StartsWith("_content/", StringComparison.OrdinalIgnoreCase) || logo.Contains("://")
            ? "/" + logo.TrimStart('/')
            : theme.url(logo);
    }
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

    /// <summary>The shared app shell for published pages, the layout of a product that has no project of its own.</summary>
    public static readonly Type RuntimeLayout = typeof(DoWhatta.Web.Studio.Components.Runtime.RuntimeAppLayout);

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
            Accent: "#E63946", HeaderLogo: "images/pictures/Konnent_Logo.png", RetiredPages: "KonnectIN",
            Stylesheet: "_content/DoWhatta.Web.Products.KonnetIN/css/konnet-app.css", DesktopSideMenu: true,
            DesktopTopBar: true, ProfileAvatar: true, InnerHeaderLogo: true, FooterLabels: false, FullSideMenu: true),
        new("Studio", "DoWhatta Studio", "Studio",
            typeof(DoWhatta.Web.Products.Studio.Layout.StudioLayout), ThemeProduct.appstudio),
        new("StudioMobile", "DoWhatta Studio Mobile", "Studio",
            typeof(DoWhatta.Web.Products.StudioMobile.Layout.StudioMobileMainLayout), ThemeProduct.KonnetIn),
        // A product made only of published pages: one entry, no project. Its pages, menus and sign-up come from its
        // own snapshot (ProductSettings:ProductId / licence); the shared app shell draws them in its colours.
        new("FieldNote", "FieldNote", "FieldNote",
            RuntimeLayout, ThemeProduct.KonnetIn, HasOwnAssembly: false,
            ThemeColor: "#0F766E", BackgroundColor: "#F0FDFA", Accent: "#0F766E"),
        // Apartments and Bewell are still empty Razor templates; the same one-entry form works for them.
    };

    public static IReadOnlyList<ProductModule> All => Modules;

    /// <summary>
    /// The module for a product made in Studio that has no entry above: only published pages (<see cref="HasOwnAssembly"/> false,
    /// the shared app shell, Konnet's look), signed in at /signin with a phone number and password. Used only where the host
    /// asks for it (ProductSettings:RuntimeFromSnapshot), so a product code nobody registered still gets the default shell.
    /// </summary>
    public static ProductModule Generic(string code) =>
        new(code.Trim(), code.Trim(), code.Trim(), RuntimeLayout, ThemeProduct.KonnetIn, HasOwnAssembly: false, SignInPath: "/signin");

    /// <summary>
    /// <see cref="Resolve"/>, except that an unregistered, non-empty code gets <see cref="Generic"/> when
    /// <paramref name="runtimeFromSnapshot"/> is true.
    /// </summary>
    public static ProductModule Resolve(string? code, bool runtimeFromSnapshot)
    {
        var module = Resolve(code);
        return runtimeFromSnapshot && !string.IsNullOrWhiteSpace(code) && module == Default ? Generic(code) : module;
    }

    /// <summary>The module for a product code (case-insensitive), or <see cref="Default"/>.</summary>
    public static ProductModule Resolve(string? code) =>
        string.IsNullOrWhiteSpace(code)
            ? Default
            : Modules.FirstOrDefault(m => string.Equals(m.Code, code.Trim(), StringComparison.OrdinalIgnoreCase)) ?? Default;
}
