using System.Net;
using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using DoWhatta.Web.Studio.Modules;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Components.Controls;
using Higgs.Blazor.Components.Platform.Mobile;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>The Admin header pieces: the desktop top bar, the avatar, the logo header on inner pages, the list's button, partner photos.</summary>
public class RuntimeAdminHeaderTests
{
    private sealed class NoJs : IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) => default;
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }

    private sealed class NoNavigation : NavigationManager
    {
        public NoNavigation() => Initialize("http://localhost/", "http://localhost/app");
    }

    private static async Task<string> Render<T>(Dictionary<string, object?> parameters) where T : IComponent
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime, NoJs>();
        services.AddSingleton<NavigationManager, NoNavigation>();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
            WebUtility.HtmlDecode((await renderer.RenderComponentAsync<T>(ParameterView.FromDictionary(parameters))).ToHtmlString()));
    }

    [Theory]
    [InlineData("Anil Kumar Sharma", "AS")]
    [InlineData("admin", "A")]
    [InlineData("  ravi  kumar ", "RK")]
    [InlineData("priya.nair", "PN")]
    [InlineData("9000000091", "")]     // a number is not a name: the avatar shows a person icon
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Initials_are_the_first_letters_of_the_first_and_last_word(string? name, string expected)
        => Assert.Equal(expected, HiggsAvatar.InitialsOf(name));

    [Fact]
    public async Task The_avatar_shows_initials_and_lays_the_photo_over_them_only_when_there_is_one()
    {
        var plain = await Render<HiggsAvatar>(new() { ["Initials"] = "AS", ["Size"] = 40 });
        Assert.Contains("higgs-avatar-initials\">AS<", plain);
        Assert.DoesNotContain("class=\"higgs-avatar-photo\"", plain);

        var withPhoto = await Render<HiggsAvatar>(new() { ["Initials"] = "AS", ["FileId"] = new string('a', 32) });
        Assert.Contains("higgs-avatar-initials\">AS<", withPhoto);
        Assert.Contains("class=\"higgs-avatar-photo\"", withPhoto);

        Assert.Contains("fa-user", await Render<HiggsAvatar>(new()));
    }

    [Fact]
    public async Task The_top_bar_lists_its_links_marks_the_current_one_and_offers_sign_out_only_when_given_one()
    {
        var items = new List<HiggsTopBarItem> { new("Dashboard", "fas fa-home", "/app/admin/dashboard", true), new("Field Partners", null, "/app/field-partners", false) };
        var html = await Render<HiggsTopBar>(new() { ["Items"] = items, ["AvatarInitials"] = "AD", ["AccountName"] = "Admin" });
        Assert.Contains("href=\"/app/admin/dashboard\"", html);
        Assert.Contains("class=\"higgs-top-bar-link higgs-top-bar-active\"", html);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "class=\"higgs-top-bar-link higgs-top-bar-active"));
        Assert.Contains("aria-current=\"page\"", html);
        Assert.DoesNotContain("Notifications", html);   // the bell needs something to handle it
        Assert.DoesNotContain("/signout", html);        // the menu is closed until the picture is pressed
    }

    [Fact]
    public async Task The_phone_header_keeps_the_back_arrow_and_title_unless_the_logo_header_is_asked_for()
    {
        var common = new Dictionary<string, object?> { ["Title"] = "Field Partner", ["ProductType"] = Higgs.Blazor.Product.Konnect, ["IsDashboardPage"] = false, ["ShowAccountButton"] = true, ["LogoUrl"] = "/logo.png" };
        var plain = await Render<HiggsPageHeader>(new(common));
        Assert.Contains("class=\"konnect-inner-title\">Field Partner<", plain);
        Assert.DoesNotContain("class=\"konnect-header konnect-inner-logo-header\"", plain);

        var logo = await Render<HiggsPageHeader>(new(common) { ["InnerPagesShowLogo"] = true, ["AvatarInitials"] = "AD", ["AvatarFileId"] = new string('b', 32) });
        Assert.Contains("class=\"konnect-header konnect-inner-logo-header\"", logo);
        Assert.Contains("src=\"/logo.png\"", logo);
        Assert.Contains("fa-arrow-left", logo);
        Assert.DoesNotContain("class=\"konnect-inner-title\"", logo);   // the page shows its own title under the header
        Assert.Contains("higgs-avatar-initials\">AD<", logo);
        Assert.DoesNotContain("fa-user-circle", logo);
    }

    [Fact]
    public async Task The_dashboard_header_shows_the_avatar_instead_of_the_plain_icon_when_one_is_given()
    {
        var html = await Render<HiggsPageHeader>(new() { ["Title"] = "Home", ["ProductType"] = Higgs.Blazor.Product.Konnect, ["IsDashboardPage"] = true, ["ShowAccountButton"] = true, ["AvatarInitials"] = "RK" });
        Assert.Contains("higgs-avatar-initials\">RK<", html);
        Assert.DoesNotContain("fa-user-circle", html);
    }

    [Fact]
    public void New_header_options_are_off_unless_a_product_turns_them_on()
    {
        foreach (var m in ProductModuleRegistry.All.Where(m => !string.Equals(m.Code, "KonnetIn", StringComparison.OrdinalIgnoreCase)))
        {
            Assert.False(m.DesktopTopBar, m.Code);
            Assert.False(m.ProfileAvatar, m.Code);
            Assert.False(m.InnerHeaderLogo, m.Code);
        }
        var konnet = ProductModuleRegistry.Resolve("KonnetIn");
        Assert.True(konnet.DesktopTopBar && konnet.ProfileAvatar && konnet.InnerHeaderLogo);
        Assert.False(ProductModuleRegistry.Default.DesktopTopBar);
    }

    private static HiggsDynamicPageModel PartnerList(string? viewAll, string rows)
    {
        FieldDto F(long id, string name, string entity, string type) => new() { FieldId = id, Name = name, EntityFieldName = entity, FieldType = type, IsVisible = true, IsActive = true, IsReadOnly = true, Row = 1, DisplayOrder = (int)id, Width = 3 };
        var section = new SectionDto
        {
            SectionId = 1, Name = "Partner list", LayoutTemplate = 8, IsVisible = true, DisplayOrder = 1,
            WorkflowJson = "{\"list\":{\"viewAll\":" + viewAll + "}}",
            Fields = new() { F(1, "Photo", "ProfilePhoto", "Image"), F(2, "Name", "FullName", "TextBox"), F(3, "City", "City", "TextBox") },
        };
        var page = new PageDto { Name = "Field Partners", Route = "field-partners", Sections = new() { section } };
        using var doc = JsonDocument.Parse(rows);
        var data = new Dictionary<long, RuntimeSectionData> { [1] = new(true, doc.RootElement.Clone()) };
        return RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto { Name = "Field Partner Management", Pages = new() { page } }, page), "2", "Portal", data, canEdit: false);
    }

    private const string Rows = "[{\"fullName\":\"Ravi Kumar\",\"city\":\"Chennai\",\"profilePhoto\":\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\"},{\"fullName\":\"Meena Iyer\",\"city\":\"Pune\",\"profilePhoto\":null}]";

    [Fact]
    public async Task A_list_link_is_a_plain_link_unless_its_metadata_says_button()
    {
        var link = PartnerList("{\"label\":\"Add Field Partner\",\"route\":\"field-partners/add\"}", Rows).Sections[0];
        Assert.StartsWith("/app/field-partners/add", link.LinkHref);
        Assert.False(link.LinkAsButton);

        var button = PartnerList("{\"label\":\"Add Field Partner\",\"route\":\"field-partners/add\",\"style\":\"button\"}", Rows).Sections[0];
        Assert.True(button.LinkAsButton);
        var html = await RuntimePageRenderTests.Render(PartnerList("{\"label\":\"Add Field Partner\",\"route\":\"field-partners/add\",\"style\":\"button\"}", Rows));
        Assert.Contains("higgs-section-link higgs-section-link-button", html);
        Assert.DoesNotContain("color-highlight\">Add Field Partner", html);   // white text on the red button, not red on red
        Assert.Contains("Add Field Partner", html);
        Assert.DoesNotContain("higgs-section-link higgs-section-link-button", await RuntimePageRenderTests.Render(PartnerList("{\"label\":\"x\",\"route\":\"y\"}", Rows)));
    }

    [Fact]
    public void A_partner_row_carries_the_photos_file_id_for_the_card_and_none_when_there_is_no_photo()
    {
        var items = PartnerList("{\"label\":\"Add\",\"route\":\"field-partners/add\"}", Rows).Sections[0].Items;
        string? Photo(int i) => items[i].Select(c => c.Value).First(v => v!.FieldType == HiggsFieldType.Image)!.FileIds;
        Assert.Equal(new string('a', 32), Photo(0));
        Assert.Null(Photo(1));
    }

    [Fact]
    public async Task A_partner_with_no_photo_is_titled_by_name_not_by_a_dash()
    {
        var html = await RuntimePageRenderTests.Render(PartnerList("{\"label\":\"Add\",\"route\":\"field-partners/add\"}", Rows));
        Assert.Contains("Meena Iyer", html);
        Assert.Contains("Ravi Kumar", html);
        Assert.DoesNotContain("\u2014", html);   // the empty photo is not the card's title
        Assert.DoesNotContain("0 photos", html);
    }

    private sealed class Api(Func<ProductApiResult<RuntimeProfileInfo>> reply) : IProductApiClient
    {
        public int Calls;
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
        {
            Calls++;
            Assert.Equal("api/product/profile/me", path);
            return Task.FromResult((ProductApiResult<T>)(object)reply());
        }
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task The_profile_is_asked_once_for_a_few_minutes_and_a_failure_is_not_kept()
    {
        var now = new DateTime(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
        var api = new Api(() => new(ProductApiStatus.Ok, new RuntimeProfileInfo("Ravi Kumar", "abc")));
        var profile = new RuntimeProfile(api, () => now);
        Assert.Equal("abc", (await profile.GetAsync())!.PhotoFileId);
        Assert.Equal("Ravi Kumar", (await profile.GetAsync())!.DisplayName);
        Assert.Equal(1, api.Calls);
        now += RuntimeProfile.KeepFor + TimeSpan.FromSeconds(1);
        await profile.GetAsync();
        Assert.Equal(2, api.Calls);

        var down = new Api(() => new(ProductApiStatus.Unreachable));
        var failing = new RuntimeProfile(down, () => now);
        Assert.Null(await failing.GetAsync());
        Assert.Null(await failing.GetAsync());
        Assert.Equal(2, down.Calls);
    }

    [Fact]
    public async Task Forget_drops_the_kept_profile_and_tells_the_header()
    {
        var now = new DateTime(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);
        var api = new Api(() => new(ProductApiStatus.Ok, new RuntimeProfileInfo("Admin", "new-photo")));
        var profile = new RuntimeProfile(api, () => now);
        var told = 0;
        profile.Forgotten += () => told++;
        await profile.GetAsync();
        profile.Forget();
        await profile.GetAsync();
        Assert.Equal(1, told);
        Assert.Equal(2, api.Calls);
    }
}
