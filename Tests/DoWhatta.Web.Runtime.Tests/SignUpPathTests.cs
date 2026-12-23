using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Where "Register" on the sign-in page goes: the published onboarding when the product has one.</summary>
public class SignUpPathTests
{
    private static ApplicationContextSnapshotDto PublicSnapshot() => JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.public.org1.json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    [Fact]
    public void A_product_with_published_onboarding_signs_up_there()
        => Assert.Equal("/app/onboarding/role", IPublicRuntime.SignUpPath(RuntimeView.ForPublic("Mobile", PublicSnapshot())));

    [Fact]
    public void A_product_with_no_open_page_keeps_its_own_sign_up()
    {
        var snapshot = PublicSnapshot();
        snapshot.Features.Clear();
        Assert.Null(IPublicRuntime.SignUpPath(RuntimeView.ForPublic("Mobile", snapshot)));
    }

    [Fact]
    public void No_public_snapshot_keeps_its_own_sign_up() => Assert.Null(IPublicRuntime.SignUpPath(null));
}
