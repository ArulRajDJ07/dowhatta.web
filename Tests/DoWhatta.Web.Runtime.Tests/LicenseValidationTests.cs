using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.Web.Platform.Service.Extension;
using DoWhatta.Web.Platform.Service.Models;
using DoWhatta.Web.Platform.Service.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>
/// Task 1.3: the start-up and background license check. A rejected or expired key blocks the app
/// (the host then shows the License problem page); a valid key opens it; a short API outage
/// after a valid check does not lock a licensed app out.
/// </summary>
public class LicenseValidationTests
{
    private sealed class FakeLicenseClient : ILicenseClient
    {
        public Func<LicenseValidationResponse>? Answer { get; set; }
        public Exception? Throw { get; set; }
        public int Calls { get; private set; }

        public Task<LicenseValidationResponse> ValidateAsync(string licenseKey, CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Throw != null) throw Throw;
            return Task.FromResult(Answer!());
        }
    }

    private static (IServiceProvider services, LicenseContext context, FakeLicenseClient client) Build(
        string? key = "KEY-123", bool requireKey = false, bool validate = true, int configOrg = 0, int configProduct = 0)
    {
        var client = new FakeLicenseClient();
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(new LicenseSettings { LicenseKey = key, RequireKey = requireKey, ValidateOnStartup = validate });
        services.AddSingleton(new ProductSettings { OrganizationId = configOrg, ProductId = configProduct });
        services.AddSingleton<LicenseContext>();
        services.AddSingleton<ILicenseClient>(client);
        var provider = services.BuildServiceProvider();
        return (provider, provider.GetRequiredService<LicenseContext>(), client);
    }

    private static LicenseValidationResponse Valid(int org = 1, int product = 2) => new()
    {
        IsValid = true,
        OrganizationId = org,
        ProductId = product,
        LicenseKey = "KEY-123",
        PermissionLevel = "Full",
        ValidationMessage = "OK"
    };

    [Fact]
    public async Task A_valid_key_opens_the_app_with_the_license_ids()
    {
        var (services, context, client) = Build(configOrg: 9, configProduct: 9);
        client.Answer = () => Valid(1, 2);

        var status = await services.ValidateLicenseAsync();

        Assert.Equal(LicenseStatus.Valid, status);
        Assert.False(context.IsBlocked);
        Assert.Equal(1, context.OrganizationId);
        Assert.Equal(2, context.ProductId);
        Assert.Equal("Full", context.PermissionLevel);
        Assert.NotNull(context.ValidatedAtUtc);
        Assert.NotNull(context.LastCheckedUtc);
    }

    [Fact]
    public async Task An_expired_key_blocks_the_app_and_keeps_the_reason()
    {
        var (services, context, client) = Build();
        client.Answer = () => new LicenseValidationResponse { IsValid = false, ValidationMessage = "License expired on 2026-11-30." };

        var status = await services.ValidateLicenseAsync();

        Assert.Equal(LicenseStatus.Invalid, status);
        Assert.True(context.IsBlocked);
        Assert.Equal("License expired on 2026-11-30.", context.Message);
    }

    [Fact]
    public async Task A_rejected_key_with_no_reason_gets_a_plain_message()
    {
        var (services, context, client) = Build();
        client.Answer = () => new LicenseValidationResponse { IsValid = false, ValidationMessage = "" };

        await services.ValidateLicenseAsync();

        Assert.True(context.IsBlocked);
        Assert.Equal("The license key was rejected.", context.Message);
    }

    [Fact]
    public async Task A_valid_answer_without_ids_is_treated_as_rejected()
    {
        var (services, context, client) = Build();
        client.Answer = () => new LicenseValidationResponse { IsValid = true, OrganizationId = 1, ProductId = null, ValidationMessage = "OK" };

        Assert.Equal(LicenseStatus.Invalid, await services.ValidateLicenseAsync());
        Assert.True(context.IsBlocked);
    }

    [Fact]
    public async Task An_unreachable_api_on_first_check_blocks_as_unreachable()
    {
        var (services, context, client) = Build();
        client.Throw = new HttpRequestException("connection refused");

        var status = await services.ValidateLicenseAsync();

        Assert.Equal(LicenseStatus.Unreachable, status);
        Assert.True(context.IsBlocked);
    }

    [Fact]
    public async Task An_endpoint_error_answer_counts_as_unreachable_not_rejected()
    {
        var (services, context, client) = Build();
        client.Answer = () => new LicenseValidationResponse { IsValid = false, ValidationMessage = "License endpoint returned 502." };

        Assert.Equal(LicenseStatus.Unreachable, await services.ValidateLicenseAsync());
        Assert.Equal("License endpoint returned 502.", context.Message);
    }

    [Fact]
    public async Task A_recheck_during_an_outage_keeps_the_earlier_valid_result()
    {
        var (services, context, client) = Build();
        client.Answer = () => Valid();
        await services.ValidateLicenseAsync();
        var validatedAt = context.ValidatedAtUtc;

        client.Throw = new HttpRequestException("timeout");
        var status = await services.ValidateLicenseAsync();

        Assert.Equal(LicenseStatus.Valid, status);
        Assert.False(context.IsBlocked);
        Assert.Equal(validatedAt, context.ValidatedAtUtc);
        Assert.Equal(2, client.Calls);
    }

    [Fact]
    public async Task A_recheck_that_finds_the_key_expired_blocks_the_app()
    {
        var (services, context, client) = Build();
        client.Answer = () => Valid();
        await services.ValidateLicenseAsync();

        client.Answer = () => new LicenseValidationResponse { IsValid = false, ValidationMessage = "License expired." };
        var status = await services.ValidateLicenseAsync();

        Assert.Equal(LicenseStatus.Invalid, status);
        Assert.True(context.IsBlocked);
    }

    [Fact]
    public async Task A_recheck_that_succeeds_clears_the_block()
    {
        var (services, context, client) = Build();
        client.Throw = new HttpRequestException("down");
        await services.ValidateLicenseAsync();
        Assert.True(context.IsBlocked);

        client.Throw = null;
        client.Answer = () => Valid();
        await services.ValidateLicenseAsync();

        Assert.False(context.IsBlocked);
        Assert.Equal(LicenseStatus.Valid, context.Status);
    }

    [Fact]
    public async Task No_key_falls_back_to_the_configured_ids_without_calling_the_api()
    {
        var (services, context, client) = Build(key: null, configOrg: 1, configProduct: 2);

        var status = await services.ValidateLicenseAsync();

        Assert.Equal(LicenseStatus.NotConfigured, status);
        Assert.False(context.IsBlocked);
        Assert.Equal(1, context.OrganizationId);
        Assert.Equal(2, context.ProductId);
        Assert.Equal(0, client.Calls);
    }

    [Fact]
    public async Task No_key_when_a_key_is_required_blocks_the_app()
    {
        var (services, context, client) = Build(key: " ", requireKey: true);

        Assert.Equal(LicenseStatus.Invalid, await services.ValidateLicenseAsync());
        Assert.True(context.IsBlocked);
        Assert.Equal(0, client.Calls);
    }

    [Fact]
    public async Task Validation_turned_off_never_blocks()
    {
        var (services, context, client) = Build(validate: false, configOrg: 3, configProduct: 4);

        Assert.Equal(LicenseStatus.Disabled, await services.ValidateLicenseAsync());
        Assert.False(context.IsBlocked);
        Assert.Equal(3, context.OrganizationId);
        Assert.Equal(0, client.Calls);
    }
}
