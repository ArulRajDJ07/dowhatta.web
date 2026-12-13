using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>The indexes the runtime session builds once per sign-in, checked against the saved API responses.</summary>
public class RuntimeViewTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static T Read<T>(string name) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name)), Json)!;

    private static RuntimeView View(string contextFile, string platform = "Mobile") =>
        new(platform, Read<ApplicationRuntimeContextDto>(contextFile), Read<ApplicationContextSnapshotDto>("snapshot.org1.json"));

    [Theory]
    [InlineData("context.field-partner.mobile.json", "home/field-partner")]
    [InlineData("context.apartment-partner.mobile.json", "home/apartment-partner")]
    [InlineData("context.brand-partner.mobile.json", "brand/dashboard")]
    [InlineData("context.admin.portal.json", "admin/dashboard")]
    public void Landing_route_is_the_roles_page(string file, string landing)
    {
        Assert.Equal(landing, View(file).LandingRoute);
    }

    [Theory]
    [InlineData("/app/tasks/", "tasks")]
    [InlineData("tasks", "tasks")]
    [InlineData("TASKS", "tasks")]
    public void Finds_pages_by_route_ignoring_slashes_and_case(string route, string expected)
    {
        var page = View("context.field-partner.mobile.json").FindPage(route.Replace("/app/", "/"));
        Assert.NotNull(page);
        Assert.Equal(expected, RuntimeRoutes.Normalize(page!.Page.Route), ignoreCase: true);
    }

    [Fact]
    public void Unknown_route_has_no_page()
    {
        Assert.Null(View("context.field-partner.mobile.json").FindPage("no/such/page"));
        Assert.Null(View("context.field-partner.mobile.json").FindPage("/"));
    }

    [Fact]
    public void Landing_comes_from_the_context_first()
    {
        Assert.Equal("context", View("context.field-partner.mobile.json").LandingSource);
    }

    [Fact]
    public void Landing_falls_back_to_the_roles_landing_when_the_context_page_is_missing()
    {
        var context = Read<ApplicationRuntimeContextDto>("context.field-partner.mobile.json");
        context.ApplicationState.LandingRoute = "/not/in/snapshot";
        var view = new RuntimeView("Mobile", context, Read<ApplicationContextSnapshotDto>("snapshot.org1.json"));

        Assert.Equal("home/field-partner", view.LandingRoute);
        Assert.Equal("role", view.LandingSource);
    }

    [Fact]
    public void Landing_falls_back_to_the_first_menu_page_the_user_can_open()
    {
        var context = Read<ApplicationRuntimeContextDto>("context.field-partner.mobile.json");
        var snapshot = Read<ApplicationContextSnapshotDto>("snapshot.org1.json");
        context.ApplicationState.LandingRoute = "/";
        snapshot.Roles.Clear();
        var view = new RuntimeView("Mobile", context, snapshot);

        var expected = view.Navigation.Select(i => RuntimeRoutes.Normalize(i.Route)).First(r => view.FindOpenPage(r) != null);
        Assert.Equal(expected, view.LandingRoute);
        Assert.Equal("menu", view.LandingSource);
    }

    [Fact]
    public void Landing_skips_pages_the_user_may_not_open()
    {
        var context = Read<ApplicationRuntimeContextDto>("context.field-partner.mobile.json");
        context.ApplicationState.LandingRoute = "admin/dashboard"; // Admin only
        var view = new RuntimeView("Mobile", context, Read<ApplicationContextSnapshotDto>("snapshot.org1.json"));

        Assert.NotNull(view.FindPage("admin/dashboard"));
        Assert.Null(view.FindOpenPage("admin/dashboard"));
        Assert.Equal("home/field-partner", view.LandingRoute);
    }

    [Fact]
    public void No_landing_when_user_has_no_page()
    {
        var context = Read<ApplicationRuntimeContextDto>("context.field-partner.mobile.json");
        var snapshot = Read<ApplicationContextSnapshotDto>("snapshot.org1.json");
        context.ApplicationState.LandingRoute = "/";
        context.NavigationModel.Items.Clear();
        snapshot.Roles.Clear();
        var view = new RuntimeView("Mobile", context, snapshot);

        Assert.Null(view.LandingRoute);
        Assert.Equal("none", view.LandingSource);
    }

    [Fact]
    public void User_with_no_role_lands_on_onboarding()
    {
        var view = View("context.no-role.mobile.json");
        Assert.Equal("onboarding/role", view.LandingRoute);
    }

    [Fact]
    public void Navigation_lists_parents_before_children_and_only_visible_items()
    {
        var view = View("context.field-partner.mobile.json");
        Assert.All(view.Navigation, i => Assert.True(i.IsVisible));
        var seen = new HashSet<long>();
        foreach (var item in view.Navigation)
        {
            if (item.ParentId is { } p && view.Navigation.Any(n => n.Id == p)) Assert.Contains(p, seen);
            seen.Add(item.Id);
        }
    }

    [Fact]
    public void Roles_and_permissions_ignore_case()
    {
        var view = View("context.field-partner.mobile.json");
        Assert.Contains("fieldpartner", view.RoleKeys);
    }
}
