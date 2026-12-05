using DoWhatta.Web.Platform.HiggsBlazor.Builder.DataProvider;
using Higgs.Blazor.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace DoWhatta.Web.Platform.Tests;

public interface ICountryLookup
{
    Task<List<Country>> GetCountries(string search);
    void DeleteEverything();
}

public sealed class Country
{
    public string Id { get; set; } = "";
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

public sealed class CountryLookup : ICountryLookup
{
    public bool DeleteCalled { get; private set; }

    public Task<List<Country>> GetCountries(string search) => Task.FromResult(new List<Country>
    {
        new() { Id = "1", Code = "IN", Name = "India" },
        new() { Id = "2", Code = "GB", Name = "United Kingdom" },
    }.Where(c => c.Name.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList());

    public void DeleteEverything() => DeleteCalled = true;
}

public class InternalLookupHandlerTests
{
    private static (InternalLookupHandler Handler, CountryLookup Service) Build(bool registerProvider = true)
    {
        var service = new CountryLookup();
        var services = new ServiceCollection();
        services.AddSingleton<ICountryLookup>(service);
        services.TryAddLookupRegistry();
        if (registerProvider)
            services.AddHiggsLookupProvider<ICountryLookup>("countries", nameof(ICountryLookup.GetCountries));

        var provider = services.BuildServiceProvider();
        var handler = new InternalLookupHandler(
            provider,
            provider.GetRequiredService<ILookupProviderRegistry>(),
            NullLogger<InternalLookupHandler>.Instance);
        return (handler, service);
    }

    private static HiggsField Field() => new() { FieldName = "Country" };

    [Theory]
    [InlineData("countries")]
    [InlineData("ICountryLookup")]
    [InlineData("DoWhatta.Web.Platform.Tests.ICountryLookup")]
    [InlineData("DoWhatta.Web.Platform.Tests.ICountryLookup, DoWhatta.Web.Platform.Tests")]
    public async Task Registered_method_is_called_by_alias_or_type_name(string serviceType)
    {
        var (handler, _) = Build();
        var lookup = new DataLookupDefinition { ServiceType = serviceType, MethodName = "getcountries" };

        var rows = (await handler.HandleAsync(Field(), lookup, "india")).ToList();

        var row = Assert.Single(rows);
        Assert.Equal("IN", row.Key);
        Assert.Equal("1", row.Value);
        Assert.Equal("India", row.Name);
    }

    [Fact]
    public async Task Method_not_on_the_allowlist_is_refused()
    {
        var (handler, service) = Build();
        var lookup = new DataLookupDefinition { ServiceType = "countries", MethodName = nameof(ICountryLookup.DeleteEverything) };

        var rows = await handler.HandleAsync(Field(), lookup);

        Assert.Empty(rows);
        Assert.False(service.DeleteCalled);
    }

    [Theory]
    [InlineData("System.IO.File", "Delete")]
    [InlineData("System.Net.WebClient", "DownloadString")]
    [InlineData("System.Diagnostics.Process", "Start")]
    [InlineData("countries", "GetType")]
    [InlineData("countries", "ToString")]
    public async Task Unregistered_types_and_object_methods_are_refused(string serviceType, string methodName)
    {
        var (handler, _) = Build();
        var lookup = new DataLookupDefinition { ServiceType = serviceType, MethodName = methodName };

        Assert.Empty(await handler.HandleAsync(Field(), lookup));
    }

    [Fact]
    public async Task Nothing_is_callable_when_no_provider_is_registered()
    {
        var (handler, _) = Build(registerProvider: false);
        var lookup = new DataLookupDefinition { ServiceType = "ICountryLookup", MethodName = "GetCountries" };

        Assert.Empty(await handler.HandleAsync(Field(), lookup));
    }

    [Fact]
    public void Registering_a_method_that_does_not_exist_fails_at_startup()
    {
        var services = new ServiceCollection();
        Assert.Throws<ArgumentException>(() =>
            services.AddHiggsLookupProvider<ICountryLookup>("countries", "NoSuchMethod"));
    }

    [Fact]
    public void Registering_with_no_methods_fails_at_startup()
    {
        var services = new ServiceCollection();
        Assert.Throws<ArgumentException>(() => services.AddHiggsLookupProvider<ICountryLookup>("countries"));
    }

    [Fact]
    public void Ambiguous_short_name_is_refused()
    {
        var registry = new LookupProviderRegistry(new[]
        {
            new LookupProviderRegistration(typeof(ICountryLookup), new[] { "GetCountries" }),
            new LookupProviderRegistration(typeof(Other.ICountryLookup), new[] { "GetCountries" }),
        });

        Assert.False(registry.TryResolve("ICountryLookup", "GetCountries", out _, out _));
        Assert.True(registry.TryResolve("DoWhatta.Web.Platform.Tests.Other.ICountryLookup", "GetCountries", out var type, out _));
        Assert.Equal(typeof(Other.ICountryLookup), type);
    }
}

internal static class TestServiceCollectionExtensions
{
    // The registry must exist even when no provider is registered (as AddHiggsBlazorBuilder does).
    public static void TryAddLookupRegistry(this IServiceCollection services)
        => Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .TryAddSingleton<ILookupProviderRegistry, LookupProviderRegistry>(services);
}
