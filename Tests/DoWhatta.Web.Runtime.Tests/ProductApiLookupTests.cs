using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.DataProvider;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Builder;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Dropdown choices from the Product API, kept per session (Stage 6.2).</summary>
public class ProductApiLookupTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static FieldDto Field(string route, string name) =>
        JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), Json)!
            .Features.SelectMany(f => f.Pages).Where(p => p.Route == route)
            .SelectMany(p => p.Sections).SelectMany(s => s.Fields).First(f => f.Name == name);

    private static HiggsField Higgs(string route, string name) => Field(route, name).ToHiggsField(1);

    private static (HiggsDataDispatcher Dispatcher, FakeApi Api) Dispatcher()
    {
        var api = new FakeApi();
        api.Bodies["api/product/lookups/apartments"] = """[{"value":"11","text":"Palm Grove"},{"value":"12","text":"Lake View"}]""";
        api.Bodies["api/product/lookups/fieldpartners"] = """{"items":[{"value":"7","text":"Ravi"}]}""";
        // The reflection-based Internal handler is registered first in the app; runtime fields must never reach it.
        var dispatcher = new HiggsDataDispatcher(new IHiggsDataLookupHandler[] { new InternalLookupHandler(null!), new ProductApiLookupHandler(api) });
        return (dispatcher, api);
    }

    [Theory]
    [InlineData("tasks/add", "Field partner", "7", "Ravi")]
    [InlineData("tasks/add", "Apartment", "11", "Palm Grove")]
    [InlineData("promote/book", "Apartment", "11", "Palm Grove")]
    public async Task Snapshot_dropdowns_fill_from_lookups_and_keep_ids(string route, string field, string id, string text)
    {
        var (dispatcher, _) = Dispatcher();
        var first = (await dispatcher.LoadDataAsync(Higgs(route, field))).First();
        Assert.Equal(id, first.Value);   // what gets saved
        Assert.Equal(text, first.Name);  // what the user sees
    }

    [Fact]
    public async Task Each_list_is_fetched_once_per_session_and_typing_filters_it()
    {
        var (dispatcher, api) = Dispatcher();
        var apartment = Higgs("promote/book", "Apartment");

        await Task.WhenAll(dispatcher.LoadDataAsync(apartment), dispatcher.LoadDataAsync(Higgs("tasks/add", "Apartment")));
        var typed = await dispatcher.LoadDataAsync(apartment, "lake");

        Assert.Equal("Lake View", Assert.Single(typed).Name);
        Assert.Equal(new[] { "api/product/lookups/apartments" }, api.Calls);
    }

    [Fact]
    public async Task A_failed_list_is_tried_again_next_time()
    {
        var (dispatcher, api) = Dispatcher();
        api.Failing = true;
        Assert.Empty(await dispatcher.LoadDataAsync(Higgs("tasks/add", "Apartment")));
        api.Failing = false;
        Assert.Equal(2, (await dispatcher.LoadDataAsync(Higgs("tasks/add", "Apartment"))).Count());
        Assert.Equal(2, api.Calls.Count);
    }

    [Fact]
    public async Task Only_product_api_paths_are_called()
    {
        var api = new FakeApi();
        var handler = new ProductApiLookupHandler(api);
        var lookup = new DataLookupDefinition { Mode = RuntimeFieldMapper.ProductApiLookupMode, Url = "https://elsewhere.example/x" };
        Assert.Empty(await handler.HandleAsync(new HiggsField(), lookup));
        Assert.Empty(api.Calls);
    }

    [Fact]
    public void No_runtime_lookup_goes_to_the_internal_or_studio_handlers()
    {
        var all = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), Json)!
            .Features.SelectMany(f => f.Pages).SelectMany(p => p.Sections).SelectMany(s => s.Fields.ToHiggsFields(s.SectionId))
            .Where(f => f.DataLookupJson != null).ToList();
        Assert.NotEmpty(all);
        var internalHandler = new InternalLookupHandler(null!);
        Assert.All(all, f =>
        {
            var lookup = JsonSerializer.Deserialize<DataLookupDefinition>(f.DataLookupJson!, Json)!;
            Assert.Equal(RuntimeFieldMapper.ProductApiLookupMode, lookup.Mode);
            Assert.False(internalHandler.CanHandle(lookup));
        });
    }

    private sealed class FakeApi : IProductApiClient
    {
        public bool Failing;
        public readonly List<string> Calls = new();
        public readonly Dictionary<string, string> Bodies = new(StringComparer.OrdinalIgnoreCase);
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public async Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
        {
            lock (Calls) Calls.Add(path);
            await Task.Yield();
            if (Failing || !Bodies.TryGetValue(path, out var body)) return new ProductApiResult<T>(ProductApiStatus.Failed);
            return new ProductApiResult<T>(ProductApiStatus.Ok, (T)(object)JsonDocument.Parse(body).RootElement.Clone());
        }
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
