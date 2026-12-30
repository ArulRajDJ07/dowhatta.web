using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

public class RuntimeFailureTests
{
    // First line of the API's plain-text 500 when a user has no page on a platform (Portal for a Mobile-only role).
    private const string NoPages500 =
        "DoWhatta.Platform.Core.Runtime.Exceptions.SnapshotValidationException: LandingRoute is undefined and navigation has no routable items.";

    [Theory]
    [InlineData(ProductApiStatus.Unauthorized, 401, null, RuntimeFailureKind.SignedOut)]
    [InlineData(ProductApiStatus.Forbidden, 403, null, RuntimeFailureKind.NoAccess)]
    [InlineData(ProductApiStatus.NotFound, 404, null, RuntimeFailureKind.NotPublished)]
    [InlineData(ProductApiStatus.NotConfigured, null, null, RuntimeFailureKind.NotSetUp)]
    [InlineData(ProductApiStatus.NoProduct, null, null, RuntimeFailureKind.NotSetUp)]
    [InlineData(ProductApiStatus.Unreachable, null, null, RuntimeFailureKind.Offline)]
    [InlineData(ProductApiStatus.Failed, 500, NoPages500, RuntimeFailureKind.NoAccess)]
    [InlineData(ProductApiStatus.Failed, 500, "System.NullReferenceException: Object reference not set", RuntimeFailureKind.ServerError)]
    [InlineData(ProductApiStatus.Failed, 400, null, RuntimeFailureKind.ServerError)]
    public void Classifies_each_failure(ProductApiStatus status, int? code, string? problem, RuntimeFailureKind expected)
    {
        Assert.Equal(expected, new RuntimeLoadError(status, "x", code, problem).Kind);
    }

    [Theory]
    [InlineData(RuntimeFailureKind.SignedOut, "/")]
    [InlineData(RuntimeFailureKind.NoAccess, "/no-access")]
    [InlineData(RuntimeFailureKind.Offline, "/app-problem/offline?returnUrl=%2Fapp%2Ftasks")]
    [InlineData(RuntimeFailureKind.ServerError, "/app-problem/servererror?returnUrl=%2Fapp%2Ftasks")]
    public void Each_failure_has_its_screen(RuntimeFailureKind kind, string path)
    {
        Assert.Equal(path, RuntimeFailure.PathFor(kind, "/app/tasks"));
    }

    [Fact]
    public void No_access_on_the_portal_says_so()
    {
        Assert.Equal("/no-access?platform=Portal", RuntimeFailure.PathFor(RuntimeFailureKind.NoAccess, "/app/x", "Portal"));
        Assert.Equal("/no-access", RuntimeFailure.PathFor(RuntimeFailureKind.NoAccess, "/app/x", "Mobile"));
    }

    [Theory]
    [InlineData("/app/tasks", "/app/tasks")]
    [InlineData("https://evil.example/x", "/app")]
    [InlineData("//evil.example/x", "/app")]
    [InlineData("/\\evil.example", "/app")]
    [InlineData(null, "/app")]
    public void Try_again_only_goes_to_app_paths(string? url, string expected)
    {
        Assert.Equal(expected, RuntimeFailure.LocalOnly(url));
    }

    [Fact]
    public void Server_errors_never_show_the_api_text_to_the_user()
    {
        var plain = new ProductApiResult<object>(ProductApiStatus.Failed, null, 500, new ApiProblem(NoPages500, null, 500, Structured: false));
        Assert.DoesNotContain("Exception", plain.Message);

        var structured400 = new ProductApiResult<object>(ProductApiStatus.Failed, null, 400, new ApiProblem("Invalid", "Name is required.", 400));
        Assert.Equal("Name is required.", structured400.Message);
    }
}
