using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>
/// Every saved runtime response must read into the API's own DTOs without error. A hand-copied model that drifts
/// (a number read as a string, say) makes the whole snapshot fail to load; these tests catch that.
/// </summary>
public class FixtureTests
{
    // Same options the web app's Product API client uses.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    public static TheoryData<string> ContextFixtures()
    {
        var data = new TheoryData<string>();
        foreach (var f in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Fixtures"), "context.*.json"))
            data.Add(Path.GetFileName(f));
        return data;
    }

    [Theory]
    [MemberData(nameof(ContextFixtures))]
    public void Context_reads_into_the_api_dto(string file)
    {
        var context = JsonSerializer.Deserialize<ApplicationRuntimeContextDto>(Fixture(file), Json);

        Assert.NotNull(context);
        Assert.False(string.IsNullOrWhiteSpace(context!.SnapshotId));
        Assert.NotEmpty(context.UserContext.RoleKeys);
        Assert.False(string.IsNullOrWhiteSpace(context.ApplicationState.LandingRoute));
        Assert.NotEmpty(context.NavigationModel.Items);
    }

    [Theory]
    [InlineData("context.admin.portal.json", "admin/dashboard")]
    [InlineData("context.field-partner.mobile.json", "home/field-partner")]
    [InlineData("context.apartment-partner.mobile.json", "home/apartment-partner")]
    [InlineData("context.brand-partner.mobile.json", "brand/dashboard")]
    [InlineData("context.no-role.mobile.json", "onboarding/role")]
    public void Each_role_has_its_landing_route(string file, string landing)
    {
        var context = JsonSerializer.Deserialize<ApplicationRuntimeContextDto>(Fixture(file), Json)!;
        Assert.Equal(landing, context.ApplicationState.LandingRoute.Trim('/'));
    }

    [Theory]
    [InlineData("snapshot.org1.json")]
    [InlineData("snapshot.public.org1.json")]
    public void Snapshot_reads_into_the_api_dto(string file)
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(Fixture(file), Json);

        Assert.NotNull(snapshot);
        Assert.NotEmpty(snapshot!.Features);
        Assert.All(snapshot.Features.SelectMany(f => f.Pages), p => Assert.False(string.IsNullOrWhiteSpace(p.Route)));
    }

    [Fact]
    public void Active_snapshot_has_every_role_and_page_of_the_contexts()
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(Fixture("snapshot.org1.json"), Json)!;
        var routes = snapshot.Features.SelectMany(f => f.Pages).Select(p => p.Route.Trim('/')).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var roles = snapshot.Roles.Select(r => r.RoleKey).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var file in new[] { "context.admin.portal.json", "context.field-partner.mobile.json", "context.apartment-partner.mobile.json", "context.brand-partner.mobile.json" })
        {
            var context = JsonSerializer.Deserialize<ApplicationRuntimeContextDto>(Fixture(file), Json)!;
            Assert.Equal(snapshot.SnapshotId, context.SnapshotId);
            Assert.Contains(context.ApplicationState.LandingRoute.Trim('/'), routes);
            Assert.Contains(context.UserContext.RoleKeys, k => roles.Contains(k));
        }
    }
}
