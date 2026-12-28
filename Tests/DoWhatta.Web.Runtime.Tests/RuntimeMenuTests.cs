using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>The menu each role sees, built from the saved API responses, and the builder's rules.</summary>
public class RuntimeMenuTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static T Read<T>(string name) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name)), Json)!;

    private static RuntimeView View(string contextFile, string platform) =>
        new(platform, Read<ApplicationRuntimeContextDto>(contextFile), Read<ApplicationContextSnapshotDto>("snapshot.org1.json"));

    private static string Describe(RuntimeMenu menu) => string.Join(" | ", menu.Groups.Select(g =>
        $"{g.Title ?? "-"}: {string.Join(", ", g.Items.Select(i => $"{i.Name}={i.Route}"))}"));

    [Fact]
    public void Field_partner_sees_their_category_only()
    {
        var menu = View("context.field-partner.mobile.json", "Mobile").Menu;
        Assert.Equal("Field Partner: Home=home/field-partner, Tasks=tasks, My Apartments=apartments, Add Apartment=apartments/add", Describe(menu));
    }

    [Fact]
    public void Admin_on_the_portal_sees_the_admin_menu()
    {
        var menu = View("context.admin.portal.json", "Portal").Menu;
        Assert.Equal("Admin: Dashboard=admin/dashboard, Approvals=admin/approvals, Field Partners=field-partners", Describe(menu));
    }

    [Theory]
    [InlineData("context.admin.mobile.json", "Mobile")]
    [InlineData("context.admin.portal.json", "Portal")]
    [InlineData("context.field-partner.mobile.json", "Mobile")]
    [InlineData("context.apartment-partner.mobile.json", "Mobile")]
    [InlineData("context.brand-partner.mobile.json", "Mobile")]
    [InlineData("context.no-role.mobile.json", "Mobile")]
    public void Every_entry_is_a_page_the_role_may_open_on_that_platform(string file, string platform)
    {
        var view = View(file, platform);
        var menu = view.Menu;

        Assert.All(menu.Groups, g => Assert.NotEmpty(g.Items));
        Assert.All(menu.Links, l => Assert.NotNull(view.FindOpenPage(l.Route)));
        var navById = view.Context.NavigationModel.Items.ToDictionary(i => i.Id);
        Assert.All(menu.Links, l => Assert.True(string.IsNullOrEmpty(navById[l.Id].Platform)
            || string.Equals(navById[l.Id].Platform, platform, StringComparison.OrdinalIgnoreCase)));
    }

    [Theory]
    [InlineData("context.apartment-partner.mobile.json", "Apartment Partner")]
    [InlineData("context.brand-partner.mobile.json", "Brand Partner")]
    public void Each_partner_sees_their_own_category(string file, string category)
    {
        var menu = View(file, "Mobile").Menu;
        Assert.Contains(menu.Groups, g => g.Title == category);
        Assert.DoesNotContain(menu.Groups, g => g.Title == "Field Partner");
    }

    [Theory]
    [InlineData("context.field-partner.mobile.json")]
    [InlineData("context.apartment-partner.mobile.json")]
    [InlineData("context.brand-partner.mobile.json")]
    [InlineData("context.admin.mobile.json")]
    public void Full_side_menu_lists_every_entry_the_role_may_open_under_its_categories(string file)
    {
        var menu = View(file, "Mobile").Menu;
        var footer = menu.Links.Take(4).ToList();   // what the footer bar takes
        var full = RuntimeSideMenu.Groups(menu, footer, full: true);
        var rest = RuntimeSideMenu.Groups(menu, footer, full: false);

        Assert.Equal(menu.Links.Select(l => l.Id).OrderBy(i => i), full.SelectMany(g => g.Items).Select(i => i.Id).OrderBy(i => i));
        Assert.All(full, g => Assert.NotEmpty(g.Items));
        Assert.DoesNotContain(rest.SelectMany(g => g.Items), i => footer.Any(f => f.Id == i.Id));
        Assert.True(full.Sum(g => g.Items.Count) >= rest.Sum(g => g.Items.Count));
    }

    // Builder rules on a hand-made navigation.

    private static RuntimeView Synthetic(params NavigationItemDto[] items)
    {
        var context = Read<ApplicationRuntimeContextDto>("context.field-partner.mobile.json"); // roles and permissions of one user
        context.NavigationModel.Items = items.ToList();
        context.UserContext.RoleKeys = new List<string> { "FieldPartner" };
        return new RuntimeView("Mobile", context, Read<ApplicationContextSnapshotDto>("snapshot.org1.json"));
    }

    private static NavigationItemDto Nav(long id, string type, string name, string? route = null, long? parent = null, int order = 0,
        string? platform = null, bool visible = true, string? pageKey = null)
        => new() { Id = id, Type = type, Name = name, Route = route, ParentId = parent, DisplayOrder = order, Platform = platform, IsVisible = visible, PageKey = pageKey };

    [Fact]
    public void Orders_by_display_order_and_puts_loose_entries_first()
    {
        var menu = Synthetic(
            Nav(1, "Category", "B", order: 2),
            Nav(2, "Category", "A", order: 1),
            Nav(3, "Menu", "Tasks", "tasks", parent: 1, order: 2),
            Nav(4, "Menu", "Apartments", "apartments", parent: 1, order: 1),
            Nav(5, "Menu", "Home", "home/field-partner", parent: 2),
            Nav(6, "Menu", "Loose", "onboarding/profile", order: 9)).Menu;

        Assert.Equal("-: Loose=onboarding/profile | A: Home=home/field-partner | B: Apartments=apartments, Tasks=tasks", Describe(menu));
    }

    [Fact]
    public void A_page_in_two_categories_is_listed_once_in_the_category_of_the_users_role()
    {
        // The field partner may open both pages; "Field Partner" is their role, so the page stays there, not in the first category.
        var menu = Synthetic(
            Nav(1, "Category", "Admin", order: 1),
            Nav(2, "Category", "Field Partner", order: 2),
            Nav(3, "Menu", "My Apartments", "apartments", parent: 1),
            Nav(4, "Menu", "My Apartments", "apartments", parent: 2),
            Nav(5, "Menu", "Tasks", "tasks", parent: 1)).Menu;

        Assert.Equal("Admin: Tasks=tasks | Field Partner: My Apartments=apartments", Describe(menu));
    }

    [Fact]
    public void A_page_in_two_categories_of_no_own_role_stays_in_the_first()
    {
        var menu = Synthetic(
            Nav(1, "Category", "X", order: 1),
            Nav(2, "Category", "Y", order: 2),
            Nav(3, "Menu", "A", "apartments", parent: 1),
            Nav(4, "Menu", "B", "apartments", parent: 2)).Menu;

        Assert.Equal("X: A=apartments", Describe(menu));
    }

    [Fact]
    public void Leaves_out_hidden_other_platform_missing_and_forbidden_pages()
    {
        var menu = Synthetic(
            Nav(1, "Category", "C"),
            Nav(2, "Menu", "Hidden", "tasks", parent: 1, visible: false),
            Nav(3, "Menu", "Portal only", "apartments", parent: 1, platform: "Portal"),
            Nav(4, "Menu", "Missing", "no/such/page", parent: 1),
            Nav(5, "Menu", "Both platforms", "home/field-partner", parent: 1),
            Nav(6, "Menu", "Brand only", "brand/dashboard", parent: 1)).Menu;

        Assert.Equal("C: Both platforms=home/field-partner", Describe(menu));
    }

    [Fact]
    public void Sub_menus_nest_and_a_menu_without_a_page_stays_for_its_children()
    {
        var menu = Synthetic(
            Nav(1, "Category", "C"),
            Nav(2, "Menu", "Apartments", null, parent: 1),
            Nav(3, "Menu", "List", "apartments", parent: 2, order: 1),
            Nav(4, "Menu", "Add", "apartments/add", parent: 2, order: 2),
            Nav(5, "Menu", "Empty parent", null, parent: 1)).Menu;

        var parent = Assert.Single(Assert.Single(menu.Groups).Items);
        Assert.Null(parent.Route);
        Assert.Equal(new[] { "apartments", "apartments/add" }, parent.Children.Select(c => c.Route));
        Assert.True(RuntimeMenu.IsCurrent(parent, "/apartments/add"));
        Assert.Equal(new[] { "apartments", "apartments/add" }, menu.Links.Select(l => l.Route));
    }

    [Fact]
    public void Entry_can_name_its_page_by_key()
    {
        var snapshot = Read<ApplicationContextSnapshotDto>("snapshot.org1.json");
        var page = snapshot.Features.SelectMany(f => f.Pages).First(p => p.Route == "tasks");
        var menu = Synthetic(Nav(1, "Menu", "By key", pageKey: page.Key)).Menu;

        Assert.Equal("tasks", Assert.Single(menu.Links).Route);
    }
}
