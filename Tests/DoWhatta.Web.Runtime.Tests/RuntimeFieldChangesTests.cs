using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>"OnFieldChange_&lt;field&gt;" steps: picking an apartment loads its saved listing; a switch can set another field.</summary>
public class RuntimeFieldChangesTests
{
    private const string Flow = """
        {"events":{
          "OnFieldChange_ApartmentId":[{"action":"callApi","url":"/api/product/apartmentavailability/for/{{Fields.ApartmentId}}","httpMethod":"GET"}],
          "OnFieldChange_EnableEntireWeek":[
            {"action":"setValue","field":"AvailableDays","value":"Mon,Tue,Wed,Thu,Fri,Sat,Sun","when":"{{Fields.EnableEntireWeek}} == true"},
            {"action":"setValue","field":"AvailableDays","value":"","when":"{{Fields.EnableEntireWeek}} == false"}]}}
        """;

    private static HiggsDynamicPageModel Page(out Dictionary<string, HiggsField> f)
    {
        HiggsField F(string entity, HiggsFieldType type) => new() { FieldName = entity, EntityFieldName = entity, FieldType = type };
        f = new[] { F("ApartmentId", HiggsFieldType.DropDown), F("IsListingEnabled", HiggsFieldType.ToggleSwitch), F("EnableEntireWeek", HiggsFieldType.ToggleSwitch),
                    F("AvailableDays", HiggsFieldType.MultiSelect), F("StartTime", HiggsFieldType.Time), F("ValidFrom", HiggsFieldType.Date) }
            .ToDictionary(x => x.EntityFieldName!);
        var model = new HiggsDynamicPageModel();
        model.Sections.Add(new HiggsDynamicSection { Cells = f.Values.Select(x => new HiggsDynamicCell { Field = x }).ToList() });
        model.MarkClean();
        return model;
    }

    private static RuntimeFieldChangePlan Plan() => RuntimeFieldChangePlan.For(new PageDto { WorkflowJson = Flow })!;

    [Fact]
    public async Task Picking_an_apartment_fills_the_form_from_its_saved_listing()
    {
        var model = Page(out var f);
        var api = new FakeApi("""{"apartmentId":7,"isListingEnabled":true,"enableEntireWeek":false,"availableDays":"Mon,Wed","startTime":"10:00:00","validFrom":"2027-01-01T00:00:00"}""");
        model.FieldChanged = field => new RuntimeFieldChanges(api).RunAsync(model, field, Plan(), RuntimeTemplateValues.For(null, null, DateTimeOffset.UtcNow));

        f["ApartmentId"].Value = "7";
        await model.RaiseFieldChangesAsync();

        Assert.Equal("api/product/apartmentavailability/for/7", api.Path);
        Assert.Equal("true", f["IsListingEnabled"].Value);
        Assert.Equal("Mon,Wed", f["AvailableDays"].Value);
        Assert.Equal("10:00", f["StartTime"].Value);
        Assert.Equal("2027-01-01", f["ValidFrom"].Value);
        Assert.Equal("7", f["ApartmentId"].Value);   // the field just picked is never overwritten
    }

    [Fact]
    public async Task An_apartment_with_no_listing_resets_the_form_and_a_failed_call_leaves_it()
    {
        var model = Page(out var f);
        var api = new FakeApi("""{"apartmentId":8,"isListingEnabled":false,"enableEntireWeek":false,"availableDays":null,"startTime":null}""");
        model.FieldChanged = field => new RuntimeFieldChanges(api).RunAsync(model, field, Plan(), RuntimeTemplateValues.For(null, null, DateTimeOffset.UtcNow));
        f["IsListingEnabled"].Value = "true";
        f["AvailableDays"].Value = "Mon";
        f["ApartmentId"].Value = "8";
        await model.RaiseFieldChangesAsync();
        Assert.Equal("false", f["IsListingEnabled"].Value);
        Assert.Null(f["AvailableDays"].Value);

        api.Fail = true;
        f["IsListingEnabled"].Value = "true";
        f["ApartmentId"].Value = "9";
        await model.RaiseFieldChangesAsync();
        Assert.Equal("true", f["IsListingEnabled"].Value);
    }

    [Fact]
    public async Task The_week_switch_ticks_every_day_and_clears_them_when_turned_off()
    {
        var model = Page(out var f);
        model.FieldChanged = field => new RuntimeFieldChanges(new FakeApi("{}")).RunAsync(model, field, Plan(), RuntimeTemplateValues.For(null, null, DateTimeOffset.UtcNow));

        f["EnableEntireWeek"].Value = "true";
        await model.RaiseFieldChangesAsync();
        Assert.Equal("Mon,Tue,Wed,Thu,Fri,Sat,Sun", f["AvailableDays"].Value);

        f["EnableEntireWeek"].Value = "false";
        await model.RaiseFieldChangesAsync();
        Assert.Equal("", f["AvailableDays"].Value);
    }

    [Fact]
    public async Task What_a_step_sets_does_not_set_the_steps_off_again()
    {
        var model = Page(out var f);
        var calls = 0;
        model.FieldChanged = field => { calls++; f["AvailableDays"].Value = "Mon"; return Task.CompletedTask; };
        f["EnableEntireWeek"].Value = "true";
        await model.RaiseFieldChangesAsync();
        await model.RaiseFieldChangesAsync();
        Assert.Equal(1, calls);
    }

    [Fact]
    public void A_page_without_field_steps_has_no_plan() => Assert.Null(RuntimeFieldChangePlan.For(new PageDto { WorkflowJson = """{"events":{"OnSave":[]}}""" }));

    private sealed class FakeApi : IProductApiClient
    {
        private readonly string _body;
        public bool Fail;
        public string? Path;
        public FakeApi(string body) => _body = body;
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
        {
            Path = path;
            if (Fail) return Task.FromResult(new ProductApiResult<T>(ProductApiStatus.Failed));
            return Task.FromResult(new ProductApiResult<T>(ProductApiStatus.Ok, JsonSerializer.Deserialize<T>(_body)));
        }
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
