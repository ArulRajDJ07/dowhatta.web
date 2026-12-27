using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Product;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>
/// The Field Partner sign-up as published (docs/konnet-onboarding-screens.sql in dowhatta.api): pick a vehicle, save, open
/// Documents. The driving license shows for a Bike only.
/// </summary>
public class RuntimeVehicleLicenseFlowTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // The JSON of the script, with its '' read as one quote.
    private const string VehicleSave = """{"mode":"internal","url":"/api/product/fieldpartner/me","httpMethod":"PATCH","payloadSource":"page","payloadMap":{"VehicleType":"VehicleType"}}""";
    private const string VehicleFlow = """{"stage":"onboarding","screen":{"kind":"choice","title":"Select Vehicle","submitText":"Next","step":3,"steps":6},"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"setValue","target":"Session.VehicleType","value":"{{Fields.VehicleType}}"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/city"}]}""";
    private const string VehicleOptions = """[{"value":"Bike","text":"Bike","description":"Driving license required","icon":"fa fa-motorcycle"},{"value":"Electric Bike","text":"Electric Bike","icon":"fa fa-charging-station"},{"value":"No Vehicle","text":"No Vehicle","icon":"fa fa-ban"}]""";
    private const string DocumentsSave = """{"mode":"internal","url":"/api/product/fieldpartner/me","httpMethod":"PATCH","payloadSource":"page","payloadMap":{"PanCard":"PanCard","ProfilePhoto":"ProfilePhoto","DrivingLicense":"DrivingLicense"}}""";
    private const string DocumentsFlow = """{"stage":"onboarding","screen":{"kind":"documents","title":"Documents Upload","submitText":"Next","step":5,"steps":6},"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"true","route":"onboarding/complete"}]}""";
    private const string LicenseCondition = "{{Session.VehicleType}} == 'Bike'";

    private static FieldDto Field(long id, string name, string type, int order, string? options = null, string? condition = null) => new()
    {
        FieldId = id, Name = name, EntityFieldName = name, FieldType = type, DisplayOrder = order, Row = order, Width = 12,
        IsRequired = true, IsVisible = true, IsActive = true, OptionsJson = options, RenderConditionExpression = condition,
    };

    private static PageDto Page(long id, string route, string save, string flow, params FieldDto[] fields) => new()
    {
        PageId = id, Key = route, Name = route, Route = route, SaveConfigJson = save, WorkflowJson = flow,
        Sections = [new SectionDto { SectionId = id * 10, Name = "S", DisplayOrder = 1, IsVisible = true, Fields = fields.ToList() }],
    };

    private sealed class Pub(RuntimeView v) : IPublicRuntime
    {
        public Task<RuntimeView?> GetAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult<RuntimeView?>(v);
        public Task<RuntimePageRef?> FindPageAsync(string platform, string? route, CancellationToken cancellationToken = default) => Task.FromResult(v.FindOpenPage(route));
    }

    private sealed class NotSignedIn : IRuntimeSession
    {
        public RuntimeSessionStatus StatusOf(string platform) => RuntimeSessionStatus.Failed;
        public RuntimeLoadError? ErrorOf(string platform) => new(ProductApiStatus.Unauthorized, "Please sign in", 401);
        public RuntimeView? ViewOf(string platform) => null;
        public Task<RuntimeView?> EnsureLoadedAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult<RuntimeView?>(null);
        public void Reset() { }
        public Task<RuntimeSnapshotChange?> CheckForUpdateAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult<RuntimeSnapshotChange?>(null);
        public event Action? Changed { add { } remove { } }
        public event Action<RuntimeSnapshotChange>? SnapshotChanged { add { } remove { } }
    }

    private sealed class Api : IProductApiClient
    {
        public readonly List<string> Sent = new();
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default)
        {
            Sent.Add($"{method} {path} {JsonSerializer.Serialize(body, Json)}");
            return Task.FromResult(new ProductApiResult<TResponse>(ProductApiStatus.Ok, default, 200));
        }
    }

    private sealed class Product : IProductContext
    {
        public int OrganizationId => 1;
        public int ProductId => 4;
        public string ProductCode => "KONNET";
        public string ProductName => "Konnet";
        public bool IsAvailable => true;
        public ProductContextSource Source => default;
    }

    private static async Task<(string[] Shown, Api Api)> PickVehicleThenOpenDocuments(string vehicle, string licenseCondition)
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.public.org1.json")), Json)!;
        var feature = snapshot.Features[0];
        feature.Pages.RemoveAll(p => p.Route is "onboarding/profile" or "onboarding/documents");
        feature.Pages.Add(Page(90, "onboarding/vehicle", VehicleSave, VehicleFlow, Field(900, "VehicleType", "RadioButton", 1, VehicleOptions)));
        feature.Pages.Add(Page(91, "onboarding/documents", DocumentsSave, DocumentsFlow,
            Field(910, "PanCard", "FileUpload", 1), Field(911, "ProfilePhoto", "FileUpload", 2), Field(912, "DrivingLicense", "FileUpload", 3, condition: licenseCondition)));

        var flow = new RuntimeSessionValues();
        var api = new Api();
        var loader = new RuntimePageLoader(api, new NotSignedIn(), new Pub(RuntimeView.ForPublic("Mobile", snapshot)), signIn: null, flow: flow);
        var saver = new RuntimePageSaver(api, new Product(), flow);

        var vehiclePage = await loader.LoadAsync("onboarding/vehicle", "Mobile", true, "/app/onboarding/vehicle");
        vehiclePage.Page!.EditableFields.Single().Value = vehicle;
        var saved = await saver.SaveAsync(vehiclePage.Page, vehiclePage.Save, vehiclePage.Values!);
        Assert.True(saved.Saved, saved.Notice);
        Assert.Equal("onboarding/city", saved.NavigateTo);

        var documents = await loader.LoadAsync("onboarding/documents", "Mobile", true, "/app/onboarding/documents");
        return (documents.Page!.ShownEditableFields.Select(f => f.EntityFieldName!).ToArray(), api);
    }

    [Fact]
    public async Task A_bike_is_asked_for_the_driving_license_after_the_vehicle_step()
    {
        var (shown, api) = await PickVehicleThenOpenDocuments("Bike", LicenseCondition);
        Assert.Contains("PATCH", api.Sent.Single());
        Assert.Contains("\"VehicleType\":\"Bike\"", api.Sent.Single());
        Assert.Equal(["PanCard", "ProfilePhoto", "DrivingLicense"], shown);
    }

    [Theory]
    [InlineData("Electric Bike")]
    [InlineData("No Vehicle")]
    public async Task Other_vehicles_are_not_asked_for_it(string vehicle)
    {
        var (shown, _) = await PickVehicleThenOpenDocuments(vehicle, LicenseCondition);
        Assert.Equal(["PanCard", "ProfilePhoto"], shown);
    }
}
