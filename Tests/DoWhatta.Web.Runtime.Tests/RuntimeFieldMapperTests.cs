using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.DataProvider;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Snapshot fields to Higgs control models (Stage 5.1).</summary>
public class RuntimeFieldMapperTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static ApplicationContextSnapshotDto Snapshot() => JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), Json)!;

    private static IEnumerable<(SectionDto Section, FieldDto Field)> AllFields() =>
        Snapshot().Features.SelectMany(f => f.Pages).SelectMany(p => p.Sections).SelectMany(s => s.Fields.Select(f => (s, f)));

    private static FieldDto Field(string page, string name) =>
        Snapshot().Features.SelectMany(f => f.Pages).Where(p => p.Key == page || p.Route == page)
            .SelectMany(p => p.Sections).SelectMany(s => s.Fields).First(f => f.Name == name);

    [Fact]
    public void Every_fixture_field_type_is_a_known_higgs_type()
    {
        var unknown = AllFields().Where(x => !RuntimeFieldMapper.TryFieldType(x.Field.FieldType, out _))
            .Select(x => $"{x.Field.Name}: {x.Field.FieldType}").Distinct().ToList();
        Assert.Empty(unknown);
    }

    [Fact]
    public void Every_fixture_field_maps_with_its_metadata()
    {
        foreach (var (section, f) in AllFields())
        {
            var h = f.ToHiggsField(section.SectionId);
            Assert.Equal(RuntimeFieldMapper.FieldType(f.FieldType), h.FieldType);
            Assert.Equal(f.Name ?? "", h.DisplayName);
            Assert.False(string.IsNullOrEmpty(h.EntityFieldName));
            Assert.Equal((int)f.FieldId, h.PageFieldId);
            Assert.Equal((int)section.SectionId, h.PageSectionId);
            Assert.InRange(h.Width ?? 0, 1, 12);
            Assert.Equal(f.IsRequired, h.IsRequired);
            Assert.Equal(f.IsReadOnly, h.IsReadOnly);
            Assert.Equal(f.Row, h.Row);
            if (f.Options is { Count: > 0 }) Assert.NotNull(h.OptionsJson);
            if (f.OptionsSource != null) Assert.NotNull(h.DataLookupJson);
        }
    }

    [Theory]
    [InlineData("TextBox", HiggsFieldType.TextBox)]
    [InlineData("Dropdown", HiggsFieldType.DropDown)]
    [InlineData("radiobutton", HiggsFieldType.RadioButton)]
    [InlineData("CheckBox", HiggsFieldType.CheckBoxSingleSelect)]
    [InlineData("20", HiggsFieldType.DropDown)]
    [InlineData(" Currency ", HiggsFieldType.Currency)]
    public void Reads_type_names_numbers_and_aliases(string name, HiggsFieldType expected)
    {
        Assert.True(RuntimeFieldMapper.TryFieldType(name, out var t));
        Assert.Equal(expected, t);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Hologram")]
    [InlineData("999")]
    public void Unknown_types_are_reported_and_fall_back_to_a_text_box(string? name)
    {
        Assert.False(RuntimeFieldMapper.TryFieldType(name, out _));
        Assert.Equal(HiggsFieldType.TextBox, RuntimeFieldMapper.FieldType(name));
    }

    [Fact]
    public void Fixed_choices_become_options_higgs_controls_read()
    {
        var h = AllFields().First(x => x.Field.Name == "I am a").Field.ToHiggsField(1);
        var items = JsonSerializer.Deserialize<List<HiggsDropDownItem>>(h.OptionsJson!)!;   // HiggsDropDown's own parse
        Assert.Equal(new[] { "FieldPartner", "ApartmentPartner", "BrandPartner" }, items.Select(i => i.Value));
        Assert.Equal("Field Partner", items[0].Text);
        Assert.Null(h.DataLookupJson);
        var question = JsonSerializer.Deserialize<List<HiggsQuestionOption>>(h.OptionsJson!)!; // HiggsQuestion's parse
        Assert.Equal(3, question.Count);
    }

    [Fact]
    public void A_plain_string_list_in_options_json_is_read_when_options_are_missing()
    {
        var f = new FieldDto { FieldId = 1, Name = "Vehicle", FieldType = "RadioButton", OptionsJson = "[\"Bike\", \"Car\"]" };
        var items = JsonSerializer.Deserialize<List<HiggsDropDownItem>>(f.ToHiggsField(1).OptionsJson!)!;
        Assert.Equal(new[] { "Bike", "Car" }, items.Select(i => i.Text));
    }

    [Fact]
    public void Loaded_choices_become_a_product_api_lookup()
    {
        var (section, f) = AllFields().First(x => x.Field.OptionsSource != null);
        var h = f.ToHiggsField(section.SectionId);
        var lookup = JsonSerializer.Deserialize<DataLookupDefinition>(h.DataLookupJson!, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        Assert.Equal(RuntimeFieldMapper.ProductApiLookupMode, lookup.Mode);
        Assert.StartsWith("/api/product/lookups/", lookup.Url);
        Assert.Equal("value", lookup.ValueField);
        Assert.Equal("text", lookup.DisplayField);
    }

    [Fact]
    public void Missing_width_and_entity_name_get_defaults()
    {
        var h = new FieldDto { FieldId = 5, Name = "City", FieldType = "TextBox", Width = 0 }.ToHiggsField(2);
        Assert.Equal(12, h.Width);
        Assert.Equal("City", h.EntityFieldName);
        Assert.Null(h.OptionsJson);
    }

    [Fact]
    public void Fields_come_in_row_then_display_order()
    {
        var fields = new[]
        {
            new FieldDto { FieldId = 1, Name = "c", Row = 2, DisplayOrder = 1 },
            new FieldDto { FieldId = 2, Name = "b", Row = 1, DisplayOrder = 2 },
            new FieldDto { FieldId = 3, Name = "a", Row = 1, DisplayOrder = 1 },
        };
        Assert.Equal(new[] { "a", "b", "c" }, fields.ToHiggsFields(1).Select(f => f.FieldName));
    }

    [Fact]
    public void Lookup_rows_become_choices()
    {
        using var doc = JsonDocument.Parse("""[{"value":7,"text":"Lake View"},{"Value":"8","Text":"Palm Court"},{"text":"no value"}]""");
        var rows = ProductApiLookupHandler.ToTemplates(doc.RootElement, "value", "text");
        Assert.Equal(new[] { "7", "8" }, rows.Select(r => r.Value));
        Assert.Equal("Palm Court", rows[1].Name);
        Assert.Single(ProductApiLookupHandler.ToTemplates(doc.RootElement, "value", "text", "palm"));

        using var wrapped = JsonDocument.Parse("""{"items":["A","B"]}""");
        Assert.Equal(2, ProductApiLookupHandler.ToTemplates(wrapped.RootElement, "value", "text").Count);
    }
}
