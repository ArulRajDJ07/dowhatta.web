using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.Product;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Saving a page (Stage 7.5).</summary>
public class RuntimeSaveTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed class FakeApi : IProductApiClient
    {
        public ProductApiResult<JsonElement> Result = new(ProductApiStatus.Ok, JsonDocument.Parse("""{"id":42}""").RootElement.Clone());
        public readonly List<(HttpMethod Method, string Path, string Body)> Sent = new();
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default)
        {
            Sent.Add((method, path, JsonSerializer.Serialize(body, Json)));
            return Task.FromResult((ProductApiResult<TResponse>)(object)Result);
        }
    }

    private sealed class FakeProduct : IProductContext
    {
        public int OrganizationId => 1;
        public int ProductId => 4;
        public string ProductCode => "KONNET";
        public string ProductName => "Konnet";
        public bool IsAvailable => true;
        public ProductContextSource Source => default;
    }

    // Add Apartment with a page-level save config, as docs/konnet-task-detail-and-saves.sql sets for the Add pages.
    private static (HiggsDynamicPageModel Page, RuntimeSavePlan? Plan) AddApartment(string? saveConfig, string? workflow = null)
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), Json)!;
        var (feature, page) = snapshot.Features.SelectMany(f => f.Pages.Select(p => (f, p))).First(x => x.p.Route == "apartments/add");
        page.SaveConfigJson = saveConfig;
        page.WorkflowJson = workflow;
        return (RuntimePageBuilder.Build(new RuntimePageRef(feature, page), "6", "Mobile"), RuntimeSavePlan.For(page));
    }

    private static void Fill(HiggsDynamicPageModel page)
    {
        foreach (var (name, value) in new[] { ("ApartmentName", "Green Park"), ("Address", "1 Main Rd"), ("City", "Bengaluru"), ("Pincode", "560001"),
                                              ("ContactPerson", "Asha"), ("ContactNumber", "9876543210"), ("BookingCharges", "1500") })
            page.EditableFields.First(f => f.EntityFieldName == name).Value = value;
    }

    private static RuntimeTemplateValues Values(string? address = null) => RuntimeTemplateValues.For(address, "u-1", DateTimeOffset.UtcNow);

    private const string AddConfig = """{"mode":"internal","url":"/api/product/apartment","method":"POST","httpMethod":"POST","payloadSource":"page","successMessage":"Apartment added"}""";
    private const string AddFlow = """{"events":{"OnSave":[{"action":"validatePage"},{"action":"save"},{"action":"evaluateRouting"}]},"routeRules":[{"route":"apartments","replace":true}]}""";

    [Fact]
    public async Task A_filled_page_is_sent_by_entity_field_name_and_says_so()
    {
        var (page, plan) = AddApartment(AddConfig, AddFlow);
        Fill(page);
        var api = new FakeApi();

        var outcome = await new RuntimePageSaver(api, new FakeProduct()).SaveAsync(page, plan, Values());

        Assert.True(outcome.Saved);
        Assert.Equal("Apartment added", outcome.Notice);
        Assert.Equal(42, outcome.Result!.Value.GetProperty("id").GetInt32());
        Assert.False(page.IsDirty);
        var (method, path, body) = Assert.Single(api.Sent);
        Assert.Equal((HttpMethod.Post, "api/product/apartment"), (method, path));
        using var doc = JsonDocument.Parse(body);
        Assert.Equal("Green Park", doc.RootElement.GetProperty("ApartmentName").GetString());
        Assert.Equal(1500m, doc.RootElement.GetProperty("BookingCharges").GetDecimal());   // typed, not text
        Assert.Empty(outcome.Remaining);
        Assert.Equal(("apartments", true), (outcome.NavigateTo, outcome.Replace));   // 7.6: routeRules after the save
    }

    [Fact]
    public async Task An_unfilled_page_is_not_sent_and_its_fields_are_marked()
    {
        var (page, plan) = AddApartment(AddConfig, AddFlow);
        var api = new FakeApi();
        var outcome = await new RuntimePageSaver(api, new FakeProduct()).SaveAsync(page, plan, Values());

        Assert.False(outcome.Saved);
        Assert.StartsWith("Please fix the", outcome.Notice);
        Assert.Empty(api.Sent);
        Assert.Equal("City is required.", page.EditableFields.First(f => f.EntityFieldName == "City").ErrorMessage);
    }

    [Fact]
    public async Task The_servers_field_errors_land_under_their_fields()
    {
        var (page, plan) = AddApartment(AddConfig);
        Fill(page);
        var api = new FakeApi
        {
            Result = new(ProductApiStatus.Failed, default, 400, new ApiProblem("One or more validation errors occurred.", null, 400,
                Errors: new Dictionary<string, string[]> { ["apartmentName"] = new[] { "That name is taken." }, ["Other"] = new[] { "Try later." } })),
        };
        var outcome = await new RuntimePageSaver(api, new FakeProduct()).SaveAsync(page, plan, Values());

        Assert.False(outcome.Saved);
        Assert.Equal("That name is taken.", page.EditableFields.First(f => f.EntityFieldName == "ApartmentName").ErrorMessage);
        Assert.Equal("Try later.", outcome.Notice);
        Assert.True(page.IsDirty);                                                               // nothing was saved
    }

    [Fact]
    public async Task A_failure_without_field_errors_says_what_went_wrong()
    {
        var (page, plan) = AddApartment(AddConfig);
        Fill(page);
        var api = new FakeApi { Result = new(ProductApiStatus.Forbidden, default, 403) };
        var outcome = await new RuntimePageSaver(api, new FakeProduct()).SaveAsync(page, plan, Values());
        Assert.Equal("You don't have access to this.", outcome.Notice);
    }

    [Fact]
    public void Payload_maps_take_bare_names_and_templates()
    {
        // As the v5 onboarding pages: bare field names, Session/Product templates; here with a route value too.
        var (page, plan) = AddApartment("""{"mode":"internal","url":"/api/product/x/{{Route.id}}","httpMethod":"patch","payloadMap":{"name":"ApartmentName","city":"{{Fields.City}}","charge":"{{Fields.BookingCharges}}","productId":"{{Product.ProductId}}","label":"{{Fields.City}} - {{Route.id}}","none":"Missing"}}""");
        Fill(page);
        var values = Values() with { Route = new Dictionary<string, string> { ["id"] = "7" } };
        var body = RuntimePageSaver.Payload(page, plan!, values, new FakeProduct());

        Assert.Equal(new[] { "name", "city", "charge", "productId", "label", "none" }, body.Keys);
        Assert.Equal("Green Park", body["name"]);
        Assert.Equal("Bengaluru", body["city"]);
        Assert.Equal(1500m, body["charge"]);
        Assert.Equal(4d, body["productId"]);
        Assert.Equal("Bengaluru - 7", body["label"]);
        Assert.Null(body["none"]);
        Assert.Equal("PATCH", plan!.Method);
    }

    [Fact]
    public async Task Hidden_fields_are_not_sent()
    {
        var (page, plan) = AddApartment(AddConfig);
        Fill(page);
        var noise = page.EditableFields.First(f => f.EntityFieldName == "NoiseRestrictionTime");
        noise.Value = "10 PM";
        page.FieldCondition = f => f != noise;
        var api = new FakeApi();
        await new RuntimePageSaver(api, new FakeProduct()).SaveAsync(page, plan, Values());
        Assert.DoesNotContain("NoiseRestrictionTime", api.Sent[0].Body);
    }

    [Theory]
    [InlineData(null, null, "Saving isn't set up for this page yet.")]
    [InlineData("""{"mode":"external","api":"platform","url":"/api/platform/onboarding/otp/send"}""", null, "This page saves to the platform API, which the app can't reach yet.")]
    [InlineData("""{"url":"/api/product/x/{{Route.id}}"}""", null, "This page can't be saved: Route.id is missing from the address.")]
    [InlineData("""{"url":"https://elsewhere.example/x"}""", null, "Saving isn't set up correctly for this page.")]
    public async Task Pages_that_cant_be_sent_say_why(string? config, string? flow, string notice)
    {
        var (page, plan) = AddApartment(config, flow);
        Fill(page);
        var api = new FakeApi();
        var outcome = await new RuntimePageSaver(api, new FakeProduct()).SaveAsync(page, plan, Values());
        Assert.False(outcome.Saved);
        Assert.Equal(notice, outcome.Notice);
        Assert.Empty(api.Sent);
    }

    // The edit page of Konnet's View and edit apartment (konnet/apartment-edit/01-apartment-edit.sql): PUT to the apartment in the address.
    [Fact]
    public void The_edit_page_saves_with_a_PUT_to_the_apartment_in_the_address()
    {
        var (page, plan) = AddApartment("""{"mode":"internal","url":"/api/product/apartments/{{Route.id}}","httpMethod":"PUT","successMessage":"Apartment saved"}""");
        Fill(page);
        var values = Values() with { Route = new Dictionary<string, string> { ["id"] = "7" } };

        Assert.Equal("PUT", plan!.Method);
        Assert.Equal("Apartment saved", plan.SuccessMessage);
        Assert.Equal("/api/product/apartments/7", RuntimeUrlTemplate.Resolve(plan.Url!, values, out _));
        Assert.Equal("Green Park", RuntimePageSaver.Payload(page, plan, values, new FakeProduct())["apartmentName"]);
    }

    [Fact]
    public void A_read_only_contact_number_is_not_sent()
    {
        var (page, plan) = AddApartment("""{"mode":"internal","url":"/api/product/apartments/{{Route.id}}","httpMethod":"PUT"}""");
        Fill(page);
        page.EditableFields.First(f => f.EntityFieldName == "ContactNumber").IsReadOnly = true;
        var body = RuntimePageSaver.Payload(page, plan!, Values() with { Route = new Dictionary<string, string> { ["id"] = "7" } }, new FakeProduct());
        Assert.DoesNotContain("contactNumber", body.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("apartmentName", body.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_section_save_config_is_used_when_the_page_has_none()
    {
        var snapshot = JsonSerializer.Deserialize<ApplicationContextSnapshotDto>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "snapshot.org1.json")), Json)!;
        var page = snapshot.Features.SelectMany(f => f.Pages).First(p => p.Route == "apartments/add");
        page.Sections[0].SaveConfigJson = """{"url":"/api/product/apartment","method":"put"}""";
        var plan = RuntimeSavePlan.For(page)!;
        Assert.Equal(("/api/product/apartment", "PUT"), (plan.Url, plan.Method));
        Assert.Equal(new[] { "validatePage", "save" }, plan.Steps.Select(RuntimeSavePlan.StepName));
    }

    // ---- where to go after saving (7.6)

    private static Dictionary<string, object?> RouteScopes(string result, string landing = "home/field-partner") => new(StringComparer.OrdinalIgnoreCase)
    {
        ["Result"] = JsonDocument.Parse(result).RootElement.Clone(),
        ["Runtime"] = new Dictionary<string, object?> { ["landingRoute"] = landing },
    };

    // The OTP-verify page's rules in docs/konnet/v5/01-konnet-v5-metadata.sql.
    private static readonly JsonElement[] OtpRules = JsonDocument.Parse("""
        [{"when":"{{Result.isNewUser}} == true && {{Result.roleKey}} == 'FieldPartner'","route":"onboarding/profile"},
         {"when":"true","route":"{{Runtime.landingRoute}}"}]
        """).RootElement.EnumerateArray().Select(e => e.Clone()).ToArray();

    [Theory]
    [InlineData("""{"isNewUser":true,"roleKey":"FieldPartner"}""", "onboarding/profile")]
    [InlineData("""{"isNewUser":false,"roleKey":"FieldPartner"}""", "home/field-partner")]
    [InlineData("""{"isNewUser":true,"roleKey":"BrandPartner"}""", "home/field-partner")]
    public void The_first_rule_that_holds_decides_where_to_go(string result, string route)
        => Assert.Equal(route, RuntimePageSaver.Route(OtpRules, RouteScopes(result))!.Value.Route);

    [Fact]
    public void Rules_that_cant_be_read_or_leave_the_app_are_skipped()
    {
        var rules = JsonDocument.Parse("""
            [{"when":"((","route":"broken"},{"route":"https://elsewhere.example"},{"route":"{{Result.missing}}x/{{Result.x}}"},{"route":"/tasks/","replace":true}]
            """).RootElement.EnumerateArray().Select(e => e.Clone()).ToList();
        Assert.Equal(("tasks", true), RuntimePageSaver.Route(rules, RouteScopes("""{}"""))!.Value);    // the one with a missing value is skipped too
        Assert.Equal(("tasks", true), RuntimePageSaver.Route(rules.Skip(3).ToList(), RouteScopes("{}"))!.Value);
        Assert.Null(RuntimePageSaver.Route(rules.Take(2).ToList(), RouteScopes("{}")));
    }

    [Fact]
    public async Task A_page_with_no_save_can_keep_a_value_and_move_on()
    {
        // As onboarding/role: validatePage, setValue Session.RoleKey from a field, then the next page.
        var (page, plan) = AddApartment(null, """{"events":{"OnSave":[{"action":"validatePage"},{"action":"setValue","target":"Session.City","value":"{{Fields.City}}"},{"action":"evaluateRouting"}]},"routeRules":[{"when":"{{Session.City}} == 'Bengaluru'","route":"apartments/{{Session.City}}"},{"route":"apartments"}]}""");
        Fill(page);
        var api = new FakeApi();
        var session = new RuntimeSessionValues();

        var outcome = await new RuntimePageSaver(api, new FakeProduct(), session).SaveAsync(page, plan, Values());

        Assert.Empty(api.Sent);
        Assert.False(outcome.Saved);
        Assert.Null(outcome.Notice);
        Assert.Equal("Bengaluru", session.All["city"]);
        Assert.Equal("apartments/Bengaluru", outcome.NavigateTo);
    }

    [Fact]
    public async Task The_servers_reply_and_the_landing_route_can_decide_the_route()
    {
        var (page, plan) = AddApartment(AddConfig, """{"events":{"OnSave":[{"action":"save"},{"action":"setValue","target":"Session.LastId","value":"{{Result.id}}"},{"action":"evaluateRouting"},{"action":"reloadRuntimeContext"}]},"routeRules":[{"when":"{{Result.id}} > 100","route":"big"},{"route":"{{Runtime.landingRoute}}"}]}""");
        Fill(page);
        var session = new RuntimeSessionValues();
        var outcome = await new RuntimePageSaver(new FakeApi(), new FakeProduct(), session).SaveAsync(page, plan, Values() with { LandingRoute = "home/apartment-partner" });

        Assert.True(outcome.Saved);
        Assert.Equal("42", session.All["LastId"]);
        Assert.Equal("home/apartment-partner", outcome.NavigateTo);
        Assert.Empty(outcome.Remaining);                                                         // reloadRuntimeContext runs too (7.7)
    }

    [Fact]
    public async Task A_failed_save_goes_nowhere()
    {
        var (page, plan) = AddApartment(AddConfig, AddFlow);
        Fill(page);
        var outcome = await new RuntimePageSaver(new FakeApi { Result = new(ProductApiStatus.Failed, default, 500) }, new FakeProduct()).SaveAsync(page, plan, Values());
        Assert.False(outcome.Saved);
        Assert.Null(outcome.NavigateTo);
    }

    [Fact]
    public async Task A_workflow_written_by_studio_runs_like_a_v5_one()
    {
        // Studio writes {"actionType":"Save","parameters":{...}}; 7.2 reads it with the shared vocabulary.
        var (page, plan) = AddApartment(AddConfig, """{"events":{"OnSave":[{"actionType":"validatePage","parameters":{}},{"actionType":"Save","parameters":{}},{"actionType":"setValue","parameters":{"target":"Session.LastId","value":"{{Result.id}}"}},{"actionType":"evaluateRouting","parameters":{}}]},"routeRules":[{"when":"true","route":"apartments/{{Result.id}}","goToStage":""}]}""");
        Fill(page);
        var session = new RuntimeSessionValues();

        var outcome = await new RuntimePageSaver(new FakeApi(), new FakeProduct(), session).SaveAsync(page, plan, Values());

        Assert.True(outcome.Saved);
        Assert.Equal("42", session.All["LastId"]);
        Assert.Equal("apartments/42", outcome.NavigateTo);
        Assert.Empty(outcome.Remaining);
    }

    [Fact]
    public async Task Navigate_and_showMessage_steps_run_after_a_save()
    {
        var (page, plan) = AddApartment(AddConfig, """{"events":{"OnSave":[{"action":"save"},{"action":"showMessage","value":"Apartment {{Result.id}} added"},{"action":"navigate","route":"apartments/{{Result.id}}","replace":true}]}}""");
        Fill(page);

        var outcome = await new RuntimePageSaver(new FakeApi(), new FakeProduct()).SaveAsync(page, plan, Values());

        Assert.True(outcome.Saved);
        Assert.Equal("Apartment 42 added", outcome.Notice);
        Assert.Equal(("apartments/42", true), (outcome.NavigateTo, outcome.Replace));
        Assert.Empty(outcome.Remaining);
    }

    [Fact]
    public async Task A_step_nothing_runs_is_still_left_for_later()
    {
        var (page, plan) = AddApartment(AddConfig, """{"events":{"OnSave":[{"action":"save"},{"actionType":"saveworkflowconfig","parameters":{}}]}}""");
        Fill(page);

        var outcome = await new RuntimePageSaver(new FakeApi(), new FakeProduct()).SaveAsync(page, plan, Values());

        Assert.True(outcome.Saved);
        Assert.Equal("saveworkflowconfig", RuntimeSavePlan.StepName(Assert.Single(outcome.Remaining)));
    }

    [Fact]
    public async Task Moving_on_from_a_page_with_no_save_leaves_nothing_unsaved()
    {
        // Live check 2026-12-23: onboarding/role asked "discard your changes?" when it moved on.
        var (page, plan) = AddApartment(null, """{"events":{"OnSave":[{"action":"validatePage"},{"action":"setValue","target":"Session.City","value":"{{Fields.City}}"},{"action":"evaluateRouting"}]},"routeRules":[{"route":"apartments"}]}""");
        Fill(page);
        Assert.True(page.IsDirty);

        var outcome = await new RuntimePageSaver(new FakeApi(), new FakeProduct(), new RuntimeSessionValues()).SaveAsync(page, plan, Values());

        Assert.Equal("apartments", outcome.NavigateTo);
        Assert.False(page.IsDirty);
    }
}
