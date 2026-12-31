using DoWhatta.Web.Studio.Components.Runtime;
using DoWhatta.Web.Studio.Modules;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>A second product from a registry entry and a theme (Stage 8.5).</summary>
public class ProductModuleTests
{
    [Fact]
    public void FieldNote_is_one_entry_with_no_project_of_its_own()
    {
        var fieldNote = ProductModuleRegistry.Resolve("fieldnote");

        Assert.Equal("FieldNote", fieldNote.Code);
        Assert.False(fieldNote.HasOwnAssembly);
        Assert.Empty(fieldNote.AdditionalAssemblies);
        Assert.Equal(typeof(RuntimeAppLayout), fieldNote.DefaultLayout);
        Assert.Equal("#0F766E", fieldNote.AccentColor);
        Assert.Equal("FieldNote", fieldNote.RetiredPagesKey);
    }

    [Fact]
    public void An_unregistered_code_runs_from_its_snapshot_only_when_the_host_asks_for_it()
    {
        Assert.Equal(ProductModuleRegistry.Default, ProductModuleRegistry.Resolve("SkillAcademy", runtimeFromSnapshot: false));

        var generic = ProductModuleRegistry.Resolve("SkillAcademy", runtimeFromSnapshot: true);
        Assert.Equal("SkillAcademy", generic.Code);
        Assert.False(generic.HasOwnAssembly);
        Assert.Equal(typeof(RuntimeAppLayout), generic.DefaultLayout);
        Assert.Equal("/signin", generic.SignInPath);

        // Registered products and an empty code are untouched by the switch.
        Assert.Null(ProductModuleRegistry.Resolve("KonnetIn", runtimeFromSnapshot: true).SignInPath);
        Assert.Equal(ProductModuleRegistry.Default, ProductModuleRegistry.Resolve("", runtimeFromSnapshot: true));
    }

    [Fact]
    public void A_product_without_a_logo_shows_its_own_icon_not_konnets()
    {
        var module = new ProductModule("Acme", "Acme", "Acme", ProductModuleRegistry.RuntimeLayout, Higgs.Blazor.Theme.Products.KonnetIn, HasOwnAssembly: false);
        var theme = new Higgs.Blazor.Theme.ThemeService();

        Assert.Equal("/" + ProductModule.DefaultIconPath, module.HeaderLogoUrl(theme));
        Assert.Equal(ProductModule.DefaultThemeColor, module.AccentColor);
        Assert.Equal("/_content/Acme/logo.svg", (module with { HeaderLogo = "_content/Acme/logo.svg" }).HeaderLogoUrl(theme));
    }

    [Fact]
    public void Konnet_keeps_its_look_in_the_shared_app_shell()
    {
        var konnet = ProductModuleRegistry.Resolve("KonnetIn");

        Assert.True(konnet.HasOwnAssembly);
        Assert.Equal("#E63946", konnet.AccentColor);
        Assert.Equal("KonnectIN", konnet.RetiredPagesKey);
        Assert.Equal(Higgs.Blazor.Product.Konnect, konnet.MobileStyle);
        Assert.EndsWith("images/pictures/Konnent_Logo.png", konnet.HeaderLogoUrl(new Higgs.Blazor.Theme.ThemeService()));
    }

    [Fact]
    public void Published_pages_open_at_app_for_every_product()
    {
        // The /app page lives in the host, so every product has it, and no product project has its own copy.
        var route = Assert.Single(typeof(RuntimePage).GetCustomAttributes(typeof(RouteAttribute), false).Cast<RouteAttribute>());
        Assert.Equal("/app/{*Route}", route.Template);
        foreach (var module in ProductModuleRegistry.All.Where(m => m.HasOwnAssembly))
            Assert.DoesNotContain(module.DefaultLayout.Assembly.GetTypes(), t =>
                t.GetCustomAttributes(typeof(RouteAttribute), false).Cast<RouteAttribute>().Any(r => r.Template.StartsWith("/app/", StringComparison.OrdinalIgnoreCase)));
    }
}
