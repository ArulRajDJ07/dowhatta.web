using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Map sections from OnLoad data (Stage 6.6).</summary>
public class RuntimeMapPinsTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();

    // Shaped like the Product API's admin home liveLocations (PartnerLocation).
    private const string Locations = """
        [{"taskId":1,"fieldPartnerId":7,"fieldPartnerName":"Ravi","title":"Flyers at Palm Grove","status":"Pending","latitude":12.9352,"longitude":77.6245},
         {"taskId":2,"fieldPartnerId":8,"fieldPartnerName":"Asha","title":"Booth","status":"Completed","latitude":12.97,"longitude":77.59},
         {"taskId":3,"title":"No position yet","latitude":0,"longitude":0}]
        """;

    private static HiggsDynamicSection AdminMap()
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), Json)!;
        var (feature, page) = snapshot.Features.SelectMany(f => f.Pages.Select(p => (f, p))).First(x => x.p.Route == "admin/dashboard");
        var section = page.Sections.First(s => s.Fields.Any(f => f.FieldType == "Map"));
        var data = new Dictionary<long, RuntimeSectionData> { [section.SectionId] = new(true, Parse(Locations)) };
        return RuntimePageBuilder.Build(new RuntimePageRef(feature, page), "6", "Portal", data).Sections.First(s => s.SectionId == section.SectionId);
    }

    [Fact]
    public void The_admin_dashboard_shows_todays_task_locations_on_one_map()
    {
        var section = AdminMap();

        Assert.True(section.IsList);
        Assert.True(section.MapOnly);        // its only field is the map
        Assert.Empty(section.Items);
        Assert.Equal(new[] { "Flyers at Palm Grove", "Booth" }, section.Markers.Select(m => m.Title)); // 0,0 has no position
        Assert.Equal((12.9352, 77.6245), (section.Markers[0].Latitude, section.Markers[0].Longitude));
        Assert.Equal("Pending", section.Markers[0].Subtitle);
    }

    [Theory]
    [InlineData("""{"latitude":12.5,"longitude":77.5}""", 12.5, 77.5)]
    [InlineData("""{"lat":"12.5","lng":"77.5"}""", 12.5, 77.5)]
    [InlineData("""{"lat":12.5,"lon":77.5}""", 12.5, 77.5)]
    [InlineData("\"12.5, 77.5\"", 12.5, 77.5)]
    [InlineData("\"somewhere\"", null, null)]
    [InlineData("""{"lat":95,"lng":77.5}""", null, null)]
    [InlineData("""{"lat":0,"lng":0}""", null, null)]
    [InlineData("null", null, null)]
    public void Positions(string json, double? lat, double? lng)
        => Assert.Equal(lat is { } y && lng is { } x ? (y, x) : null, RuntimeMapPins.Position(Parse(json)));

    [Fact]
    public void Other_columns_title_the_pins_and_stay_in_the_list()
    {
        var map = new HiggsField { FieldType = HiggsFieldType.Map, EntityFieldName = "where" };
        var name = new HiggsField { FieldType = HiggsFieldType.TextBox, EntityFieldName = "name" };
        var city = new HiggsField { FieldType = HiggsFieldType.TextBox, EntityFieldName = "city" };
        var pins = RuntimeMapPins.For(Parse("""[{"name":"Palm Grove","city":"Bengaluru","where":"12.9,77.6"}]"""), map, new[] { name, city });

        var pin = Assert.Single(pins);
        Assert.Equal(("Palm Grove", "Bengaluru", 12.9, 77.6), (pin.Title, pin.Subtitle, pin.Latitude, pin.Longitude));
    }

    [Fact]
    public void One_record_bound_as_a_list_is_one_pin_and_no_record_is_none()
    {
        var map = new HiggsField { FieldType = HiggsFieldType.Map, EntityFieldName = "Map" };
        var pins = RuntimeMapPins.For(Parse("""{"latitude":13.0827,"longitude":80.2707,"accuracyMeters":12}"""), map, Array.Empty<HiggsField>());
        Assert.Single(pins);
        Assert.Equal((13.0827, 80.2707), (pins[0].Latitude, pins[0].Longitude));
        Assert.Empty(RuntimeMapPins.For(Parse("null"), map, Array.Empty<HiggsField>()));
    }
}
