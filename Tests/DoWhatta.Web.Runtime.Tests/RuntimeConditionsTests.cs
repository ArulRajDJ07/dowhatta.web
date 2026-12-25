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

/// <summary>A label or link with a render condition is left out while the condition is false (e.g. a notice the API only sends sometimes).</summary>
public class RuntimeDisplayConditionTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Add Apartment's first section loads a draft; it holds a notice (label) and a link shown only when the draft has a notice.
    private static HiggsDynamicPageModel AddApartment(string draft)
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), Json)!;
        var (feature, page) = snapshot.Features.SelectMany(f => f.Pages.Select(p => (f, p))).First(x => x.p.Route == "apartments/add");
        var first = page.Sections.OrderBy(s => s.DisplayOrder).First();
        first.Fields.Add(new FieldDto { FieldId = 9001, Name = "Profile notice", EntityFieldName = "ProfileNotice", FieldType = "Label", IsReadOnly = true, IsVisible = true, IsActive = true, RenderConditionExpression = "Fields.ProfileNotice" });
        first.Fields.Add(new FieldDto { FieldId = 9002, Name = "Finish your profile", EntityFieldName = "FinishProfile", FieldType = "Link", Value = "onboarding/profile", IsReadOnly = true, IsVisible = true, IsActive = true, RenderConditionExpression = "Fields.ProfileNotice" });
        using var doc = JsonDocument.Parse(draft);
        return RuntimePageBuilder.Build(new RuntimePageRef(feature, page), "6", "Mobile",
            page.Sections.Where(s => s.SectionId == first.SectionId || s.Name == "Contact")   // both sections load the draft
                .ToDictionary(s => s.SectionId, s => new RuntimeSectionData(false, doc.RootElement.Clone())),
            values: RuntimeTemplateValues.For(null, "u-1", DateTimeOffset.UtcNow));
    }

    private static List<HiggsDisplayValue> Shown(HiggsDynamicPageModel m)
        => m.Sections.SelectMany(s => s.Cells).Select(c => c.Value).OfType<HiggsDisplayValue>().ToList();

    [Fact]
    public void The_notice_and_its_link_show_when_the_draft_has_a_notice()
    {
        var page = AddApartment("""{"contactNumber":"9876543210","profileNotice":"Finish your profile."}""");
        var shown = Shown(page);
        Assert.Contains(shown, v => v.Key == "ProfileNotice" && v.Text == "Finish your profile.");
        Assert.Contains(shown, v => v.Key == "FinishProfile" && v.Href == "/app/onboarding/profile");
    }

    [Theory]
    [InlineData("""{"contactNumber":null,"profileNotice":null}""")]
    [InlineData("""{"contactNumber":"9876543210"}""")]
    [InlineData("""{"profileNotice":""}""")]
    public void They_are_left_out_when_the_draft_has_none(string draft)
    {
        var page = AddApartment(draft);
        Assert.DoesNotContain(Shown(page), v => v.Key is "ProfileNotice" or "FinishProfile");
    }

    [Fact]
    public void The_contact_number_is_filled_in_from_the_draft_and_stays_editable()
    {
        var page = AddApartment("""{"contactNumber":"9876543210"}""");
        var contact = page.EditableFields.First(f => f.EntityFieldName == "ContactNumber");
        Assert.Equal("9876543210", contact.Value);
        Assert.False(contact.IsReadOnly);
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

    // Campaign Details: a read-only "Access" loaded from the API decides which reply inputs show.
    private static (Func<HiggsField, bool> shown, HiggsField decision, HiggsField message) Reply(string? access, string? inputAccess = null)
    {
        var decision = new HiggsField { EntityFieldName = "Decision", FieldName = "Your answer", RenderConditionExpression = "{{Fields.Access}} == 'Can reply'" };
        var message = new HiggsField { EntityFieldName = "Message", FieldName = "Message", RenderConditionExpression = "{{Fields.Access}} != 'View only'" };
        var model = new HiggsDynamicPageModel
        {
            Sections =
            {
                new HiggsDynamicSection { Cells = { new HiggsDynamicCell { Value = new HiggsDisplayValue { Label = "Your access", Key = "Access", Raw = access, Text = access } } } },
                new HiggsDynamicSection { Cells = { new HiggsDynamicCell { Field = message }, new HiggsDynamicCell { Field = decision } } },
            },
        };
        if (inputAccess != null) model.Sections[1].Cells.Add(new HiggsDynamicCell { Field = new HiggsField { EntityFieldName = "Access", Value = inputAccess } });
        return (RuntimeConditions.For(model, RuntimeTemplateValues.For(null, "u-1", DateTimeOffset.UtcNow))!, decision, message);
    }

    [Theory]
    [InlineData("Can reply", true, true)]
    [InlineData("Can comment", false, true)]
    [InlineData("View only", false, false)]
    public void A_read_only_value_loaded_with_the_page_can_decide_a_condition(string access, bool decisionShown, bool messageShown)
    {
        var (shown, decision, message) = Reply(access);
        Assert.Equal(decisionShown, shown(decision));
        Assert.Equal(messageShown, shown(message));
    }

    [Fact]
    public void An_input_wins_over_a_shown_value_of_the_same_name()
    {
        var (shown, decision, _) = Reply("View only", inputAccess: "Can reply");
        Assert.True(shown(decision));
    }

    [Fact]
    public void A_value_with_nothing_loaded_is_left_out_so_the_condition_reads_as_before()
    {
        var (shown, decision, message) = Reply(null);
        Assert.False(shown(decision));   // nothing to compare: "==" is false, as before this change
        Assert.True(shown(message));
    }
}
