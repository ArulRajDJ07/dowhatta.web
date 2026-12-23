using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Messages under each field (Stage 7.4).</summary>
public class RuntimeValidationTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static HiggsDynamicPageModel AddApartment()
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), Json)!;
        var (feature, page) = snapshot.Features.SelectMany(f => f.Pages.Select(p => (f, p))).First(x => x.p.Route == "apartments/add");
        return RuntimePageBuilder.Build(new RuntimePageRef(feature, page), "6", "Mobile");
    }

    private static HiggsField F(HiggsFieldType type, string? value, string? rules = null, bool required = false)
        => new() { DisplayName = "Code", FieldName = "code", FieldType = type, Value = value, ValidationRulesJson = rules, IsRequired = required };

    [Theory]
    [InlineData(HiggsFieldType.TextBox, "", null, true, "Code is required.")]
    [InlineData(HiggsFieldType.TextBox, "  ", null, true, "Code is required.")]
    [InlineData(HiggsFieldType.TextBox, "", """{"required":"true"}""", false, "Code is required.")]
    [InlineData(HiggsFieldType.TextBox, "", null, false, null)]
    [InlineData(HiggsFieldType.ToggleSwitch, "", null, true, null)]              // a switch always has a value
    [InlineData(HiggsFieldType.Number, "abc", null, false, "Enter a valid number.")]
    [InlineData(HiggsFieldType.Date, "31/31/2026", null, false, "Enter a valid date.")]
    [InlineData(HiggsFieldType.TextBox, "a", """{"minLength":2}""", false, "Use at least 2 characters.")]
    [InlineData(HiggsFieldType.TextBox, "abcdef", """{"maxLength":"5"}""", false, "Use at most 5 characters.")]
    [InlineData(HiggsFieldType.Number, "0", """{"min":1,"max":100}""", false, "Enter 1 or more.")]
    [InlineData(HiggsFieldType.Number, "100.5", """{"min":1,"max":100}""", false, "Enter 100 or less.")]
    [InlineData(HiggsFieldType.Number, "50", """{"min":1,"max":100}""", false, null)]
    [InlineData(HiggsFieldType.Email, "a@b", null, false, "Enter a valid email address.")]
    [InlineData(HiggsFieldType.Email, "a@b.in", null, false, null)]
    [InlineData(HiggsFieldType.Telephone, "12345", null, false, "Enter a valid 10-digit mobile number.")]
    [InlineData(HiggsFieldType.Telephone, "+91 98765 43210", null, false, null)]
    [InlineData(HiggsFieldType.TextBox, "ka01", """{"pattern":"^[A-Z]{2}\\d+$"}""", false, "Code isn't in the right format.")]
    [InlineData(HiggsFieldType.TextBox, "KA01", """{"regex":"^[A-Z]{2}\\d+$"}""", false, null)]
    [InlineData(HiggsFieldType.TextBox, "x", """{"pattern":"(["}""", false, null)]          // a bad pattern doesn't block
    [InlineData(HiggsFieldType.TextBox, "a", """{"minLength":2,"message":"Too short!"}""", false, "Too short!")]
    [InlineData(HiggsFieldType.TextBox, "a", "not json", false, null)]
    public void One_message_per_field(HiggsFieldType type, string value, string? rules, bool required, string? expected)
        => Assert.Equal(expected, RuntimeValidation.Check(F(type, value, rules, required)));

    [Fact]
    public void A_page_check_covers_shown_fields_and_a_fix_clears_the_message()
    {
        var page = AddApartment();
        var errors = RuntimeValidation.Check(page);
        var city = page.EditableFields.First(f => f.EntityFieldName == "City");
        Assert.Equal("City is required.", errors[city]);
        Assert.DoesNotContain(errors.Keys, f => f.FieldType == HiggsFieldType.ToggleSwitch);

        foreach (var (field, message) in errors) field.ErrorMessage = message;
        city.Value = "Bengaluru";
        page.RecheckErrors();
        Assert.Null(city.ErrorMessage);
        Assert.NotNull(page.EditableFields.First(f => f.EntityFieldName == "Address").ErrorMessage);

        page.ClearErrors();
        Assert.All(page.EditableFields, f => Assert.Null(f.ErrorMessage));
    }

    [Fact]
    public void Server_field_errors_find_their_fields_ignoring_case()
    {
        var page = AddApartment();
        var body = JsonDocument.Parse("""
            {"title":"One or more validation errors occurred.","status":400,
             "errors":{"ApartmentName":["Name is taken."],"request.city":"City isn't served yet.","$.pincode":["Bad PIN."],"Foo":["Something else."],"Empty":[]}}
            """).RootElement;
        var parsed = ApiProblem.FieldErrors(body)!;
        Assert.Equal(4, parsed.Count);                                // "Empty" has no message

        var matched = RuntimeValidation.FromServer(page, parsed, out var unmatched);
        Assert.Equal("Name is taken.", matched[page.EditableFields.First(f => f.EntityFieldName == "ApartmentName")]);
        Assert.Equal("City isn't served yet.", matched[page.EditableFields.First(f => f.EntityFieldName == "City")]);
        Assert.Equal("Bad PIN.", matched[page.EditableFields.First(f => f.EntityFieldName == "Pincode")]);
        Assert.Equal(new[] { "Something else." }, unmatched);
        Assert.Null(ApiProblem.FieldErrors(JsonDocument.Parse("""{"title":"x"}""").RootElement));
    }

    [Fact]
    public void A_value_the_server_cant_read_is_explained_in_the_fields_words()
    {
        // As the live check on 2026-12-23: an empty Booking charges was sent as null to a decimal.
        var page = AddApartment();
        var body = JsonDocument.Parse("""
            {"title":"One or more validation errors occurred.","status":400,
             "errors":{"request":["The request field is required."],
                       "$.BookingCharges":["The JSON value could not be converted to System.Decimal. Path: $.BookingCharges | LineNumber: 0 | BytePositionInLine: 332."]}}
            """).RootElement;
        var matched = RuntimeValidation.FromServer(page, ApiProblem.FieldErrors(body), out var unmatched);

        var charges = page.EditableFields.First(f => f.EntityFieldName == "BookingCharges");
        Assert.EndsWith("is required.", matched[charges]);
        Assert.DoesNotContain("JSON", matched[charges]);
        Assert.Empty(unmatched);                                       // no "The request field is required."

        charges.Value = "abc";
        Assert.EndsWith("isn't in the right format.", RuntimeValidation.FromServer(page, ApiProblem.FieldErrors(body), out _)[charges]);
    }
}
