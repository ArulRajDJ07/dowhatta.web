using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>A form field's default that names a value, e.g. "{{Query.apartmentId}}" for a form opened from a list.</summary>
public class RuntimeFormDefaultsTests
{
    private static string? DefaultFor(string? value, string path)
    {
        var page = new PageDto
        {
            Name = "Booking", Route = "promote/book",
            Sections = new() { new SectionDto { SectionId = 1, Name = "Booking", IsVisible = true, Fields = new()
            {
                new FieldDto { FieldId = 1, Name = "Apartment", EntityFieldName = "ApartmentId", FieldType = "TextBox", Value = value, IsVisible = true, IsActive = true },
            } } },
        };
        var model = RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto { Name = "Promote", Pages = new() { page } }, page), "1", "Mobile",
            values: RuntimeTemplateValues.For(path, null, DateTimeOffset.UtcNow));
        return model.Sections[0].Cells[0].Field!.Value;
    }

    [Theory]
    [InlineData("{{Query.apartmentId}}", "/app/promote/book?apartmentId=10", "10")]
    [InlineData("{{Query.apartmentId}}", "/app/promote/book", null)]
    [InlineData("Pending", "/app/promote/book?apartmentId=10", "Pending")]
    public void A_default_is_filled_from_the_address(string value, string path, string? expected)
        => Assert.Equal(expected, DefaultFor(value, path));
}
