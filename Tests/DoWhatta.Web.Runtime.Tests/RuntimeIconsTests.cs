using DoWhatta.Web.Platform.Service.Runtime;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

public class RuntimeIconsTests
{
    [Theory]
    [InlineData("fas fa-star", null, null, "fas fa-star")]        // a Font Awesome class as given
    [InlineData("far fa-bell", null, null, "far fa-bell")]
    [InlineData("fa-star", null, null, "fas fa-star")]            // bare fa- gets the solid style
    [InlineData("home", null, null, "fas fa-home")]               // the snapshot's icon words
    [InlineData("bike", null, null, "fas fa-bicycle")]
    [InlineData("megaphone", null, null, "fas fa-bullhorn")]
    [InlineData("shield", null, null, "fas fa-shield-alt")]
    [InlineData("Building", null, null, "fas fa-building")]
    [InlineData(null, "tasks", "Tasks", "fas fa-tasks")]           // no icon: from the route
    [InlineData("", "apartments/add", "Add Apartment", "fas fa-plus-circle")]
    [InlineData(null, "brand/dashboard", "Dashboard", "fas fa-tachometer-alt")]
    [InlineData(null, "availability/bookings", "Bookings", "fas fa-calendar-check")]
    [InlineData("chart-line", "availability/forecast", "Forecast", "fas fa-chart-line")] // a bare FA name with a dash is used as given
    [InlineData("user-edit", null, null, "fas fa-user-edit")]
    [InlineData("sparkles", "promote/requests", "Requests", "fas fa-inbox")] // unknown word: from the route
    [InlineData(null, "x/y", "My Things", RuntimeIcons.Default)]
    [InlineData(null, null, null, RuntimeIcons.Default)]
    public void Resolves_to_a_font_awesome_class(string? icon, string? route, string? name, string expected)
        => Assert.Equal(expected, RuntimeIcons.Resolve(icon, route, name));

    [Fact]
    public void Every_field_partner_footer_entry_gets_its_own_icon()
    {
        var items = new[] { ("home", "home/field-partner", "Home"), (null, "tasks", "Tasks"), (null, "apartments", "My Apartments"), (null, "apartments/add", "Add Apartment") };
        var classes = items.Select(i => RuntimeIcons.Resolve(i.Item1, i.Item2, i.Item3)).ToList();
        Assert.Equal(classes.Count, classes.Distinct().Count());
        Assert.DoesNotContain(RuntimeIcons.Default, classes);
    }
}
