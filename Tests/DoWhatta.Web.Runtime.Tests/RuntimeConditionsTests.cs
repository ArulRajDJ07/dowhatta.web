using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Field render conditions (Stage 5.7).</summary>
public class RuntimeConditionsTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Add Apartment, with "Noise restriction time" shown only when advance booking is on.
    private static HiggsDynamicPageModel AddApartment(string condition = "{{Fields.IsBookingAdvanceRequired}} == true", string? address = null)
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), Json)!;
        var (feature, page) = snapshot.Features.SelectMany(f => f.Pages.Select(p => (f, p))).First(x => x.p.Route == "apartments/add");
        var noise = page.Sections.SelectMany(s => s.Fields).First(f => f.EntityFieldName == "NoiseRestrictionTime");
        noise.RenderConditionExpression = condition;
        noise.IsRequired = true; // so we can see a hidden field isn't asked for
        return RuntimePageBuilder.Build(new RuntimePageRef(feature, page), "6", "Mobile",
            values: RuntimeTemplateValues.For(address, "u-1", DateTimeOffset.UtcNow));
    }

    private static HiggsField Field(HiggsDynamicPageModel m, string entity) => m.EditableFields.First(f => f.EntityFieldName == entity);

    [Fact]
    public void A_field_hides_when_its_condition_is_false_and_shows_when_it_becomes_true()
    {
        var page = AddApartment();
        var noise = Field(page, "NoiseRestrictionTime");
        var advance = Field(page, "IsBookingAdvanceRequired");

        advance.Value = "false";
        Assert.False(page.IsShown(noise));
        Assert.DoesNotContain(noise, page.ShownEditableFields);
        Assert.DoesNotContain(noise.DisplayName, RuntimePageBuilder.MissingRequired(page));       // hidden: not asked for
        Assert.False(RuntimeFormValues.Read(page).Values.ContainsKey("NoiseRestrictionTime"));     // and not saved

        advance.Value = "true";
        Assert.True(page.IsShown(noise));
        Assert.Contains(noise.DisplayName, RuntimePageBuilder.MissingRequired(page));
    }

    [Fact]
    public void Fields_without_conditions_always_show()
    {
        var page = AddApartment();
        Assert.All(page.EditableFields.Where(f => f.EntityFieldName != "NoiseRestrictionTime"), f => Assert.True(page.IsShown(f)));
    }

    [Theory]
    [InlineData("{{Fields.City}} == 'Bengaluru'", "Bengaluru", true)]
    [InlineData("{{Fields.City}} == 'Bengaluru'", "Chennai", false)]
    [InlineData("Fields.BookingWindowDays > 7", "", false)]          // number not filled in: nothing to compare
    [InlineData("{{Query.mode}} == 'full'", "", true)]               // from the address
    [InlineData("{{User.id}} == 'u-1'", "", true)]
    [InlineData("this is not a rule ((", "", true)]                 // a broken condition never hides an input
    public void Conditions_read_the_form_the_address_and_the_user(string condition, string city, bool shown)
    {
        var page = AddApartment(condition, "/app/apartments/add?mode=full");
        Field(page, "City").Value = city;
        Assert.Equal(shown, page.IsShown(Field(page, "NoiseRestrictionTime")));
    }

    [Fact]
    public void Numbers_compare_as_numbers()
    {
        var page = AddApartment("{{Fields.BookingWindowDays}} >= 10");
        Field(page, "BookingWindowDays").Value = "9";
        Assert.False(page.IsShown(Field(page, "NoiseRestrictionTime")));
        Field(page, "BookingWindowDays").Value = "12";
        Assert.True(page.IsShown(Field(page, "NoiseRestrictionTime")));
    }
}

/// <summary>Render conditions that read a value an earlier step of the flow kept ({{Session.x}}).</summary>
public class RuntimeSessionConditionTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static (HiggsDynamicPageModel Page, HiggsField Licence) Documents(string? vehicle)
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), Json)!;
        var (feature, page) = snapshot.Features.SelectMany(f => f.Pages.Select(p => (f, p))).First(x => x.p.Route == "apartments/add");
        var field = page.Sections.SelectMany(s => s.Fields).First(f => f.EntityFieldName == "NoiseRestrictionTime");
        field.RenderConditionExpression = "{{Session.VehicleType}} == 'Bike'";
        field.IsRequired = true;
        var session = new Dictionary<string, string?>();
        if (vehicle != null) session["VehicleType"] = vehicle;
        var values = RuntimeTemplateValues.For(null, "u-1", DateTimeOffset.UtcNow) with { Session = session };
        var model = RuntimePageBuilder.Build(new RuntimePageRef(feature, page), "6", "Mobile", values: values);
        return (model, model.EditableFields.First(f => f.EntityFieldName == "NoiseRestrictionTime"));
    }

    [Theory]
    [InlineData("Bike", true)]
    [InlineData("No Vehicle", false)]
    [InlineData("Electric Bike", false)]
    public void A_field_shows_by_a_choice_made_on_an_earlier_step(string vehicle, bool shown)
    {
        var (page, licence) = Documents(vehicle);
        Assert.Equal(shown, page.IsShown(licence));
        Assert.Equal(shown, RuntimePageBuilder.MissingRequired(page).Contains(licence.DisplayName));
    }

    [Fact]
    public void With_no_earlier_choice_the_field_stays_hidden()
    {
        var (page, licence) = Documents(null);
        Assert.False(page.IsShown(licence));
    }
}
