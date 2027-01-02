using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Snapshot pages to Higgs page models, and how /app addresses open (Stage 5.2).</summary>
public class RuntimePageTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static T Read<T>(string name) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name)), Json)!;

    private static RuntimeView View(string context = "context.field-partner.mobile.json") =>
        new("Mobile", Read<ApplicationRuntimeContextDto>(context), Read<ApplicationContextSnapshotDto>("snapshot.org1.json"));

    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();

    private static HiggsDisplayValue Value(HiggsDynamicSection s, string label) => s.Cells.Select(c => c.Value).First(v => v?.Label == label)!;

    // ---- the page model

    [Fact]
    public void Every_fixture_page_builds_and_keeps_every_visible_field()
    {
        foreach (var feature in View().Snapshot.Features)
            foreach (var page in feature.Pages)
            {
                var model = RuntimePageBuilder.Build(new RuntimePageRef(feature, page), "6", "Mobile");
                var expected = RuntimePageBuilder.Sections(page).Select(s => s.Fields.Count(f => f.IsVisible && f.IsActive));
                Assert.Equal(expected, model.Sections.Select(s => s.IsList ? s.Columns.Count : s.Cells.Count));
                Assert.All(model.Sections.SelectMany(s => s.Cells), c => Assert.True(c.Field != null ^ c.Value != null));
            }
    }

    [Fact]
    public void Home_shows_stats_progress_and_buttons()
    {
        var match = View().FindPage("home/field-partner")!;
        var progress = match.Page.Sections.First(s => s.Name == "Today's progress");
        var data = new Dictionary<long, RuntimeSectionData> { [progress.SectionId] = new(false, Parse("""{"completed":2,"total":5,"percent":40}""")) };
        var model = RuntimePageBuilder.Build(match, "6", "Mobile", data);

        var s = model.Sections.First(x => x.Title == "Today's progress");
        Assert.Equal("2", Value(s, "Completed").Text);
        Assert.True(Value(s, "Completed").IsStat);
        Assert.Equal(40, Value(s, "Progress").Percent);

        // Digits the API sends as text (a mobile number) are text, not a big count.
        var text = RuntimePageBuilder.Build(match, "6", "Mobile", new Dictionary<long, RuntimeSectionData> { [progress.SectionId] = new(false, Parse("""{"completed":"9000000001","total":5,"percent":40}""")) });
        Assert.False(Value(text.Sections.First(x => x.Title == "Today's progress"), "Completed").IsStat);

        var actions = model.Sections.First(x => x.Title == "Quick actions");
        Assert.Equal("/app/apartments/add", Value(actions, "Add apartment").Href);
        Assert.False(model.CanSave);
    }

    [Fact]
    public void Tasks_is_a_list_with_and_without_records()
    {
        var match = View().FindPage("tasks")!;
        var empty = Assert.Single(RuntimePageBuilder.Build(match, "6", "Mobile").Sections);
        Assert.True(empty.IsList);
        Assert.Empty(empty.Items);
        Assert.Equal(new[] { "Task", "Location", "Date", "Status" }, empty.Columns);

        var id = match.Page.Sections.Single().SectionId;
        var data = new Dictionary<long, RuntimeSectionData>
        {
            [id] = new(true, Parse("""[{"title":"Flyers","location":"Anna Nagar","scheduledDate":"2026-12-20T00:00:00","status":"Pending"},{"title":"Booth"}]"""))
        };
        var list = Assert.Single(RuntimePageBuilder.Build(match, "6", "Mobile", data).Sections);
        Assert.Equal(new[] { "Flyers", "Anna Nagar", "20 Dec 2026", "Pending" }, list.Items[0].Select(c => c.Value!.Text));
        Assert.Equal(RuntimeDisplayFormat.Empty, list.Items[1][1].Value!.Text); // a missing value reads as a dash
    }

    [Fact]
    public void Add_apartment_is_a_form_that_names_its_missing_required_fields()
    {
        var match = View().FindPage("apartments/add")!;
        var fields = match.Page.Sections.SelectMany(s => s.Fields).ToList();
        fields.ForEach(f => f.IsRequired = f.Name is "City" or "Email" or "Advance booking required");
        var model = RuntimePageBuilder.Build(match, "6", "Mobile");

        Assert.True(model.CanSave);
        Assert.Equal(new[] { "City", "Email" }, RuntimePageBuilder.MissingRequired(model));
        model.EditableFields.First(f => f.DisplayName == "City").Value = "Madurai";
        Assert.Equal(new[] { "Email" }, RuntimePageBuilder.MissingRequired(model));
    }

    [Fact]
    public void Wrongly_typed_values_show_as_they_are()
    {
        var page = new PageDto
        {
            Sections = new() { new SectionDto { SectionId = 1, IsVisible = true, Fields = new()
            {
                new FieldDto { FieldId = 1, Name = "Price", FieldType = "Currency", EntityFieldName = "price", IsActive = true, IsReadOnly = true },
                new FieldDto { FieldId = 2, Name = "Fee", FieldType = "Currency", EntityFieldName = "fee", IsActive = true, IsReadOnly = true },
                new FieldDto { FieldId = 3, Name = "When", FieldType = "Date", EntityFieldName = "when", IsActive = true, IsReadOnly = true },
            } } }
        };
        var data = new Dictionary<long, RuntimeSectionData> { [1] = new(false, Parse("""{"price":150000,"fee":"free","when":"soon"}""")) };
        var s = RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto(), page), null, "Mobile", data).Sections[0];
        Assert.Equal("₹1,50,000", Value(s, "Price").Text);
        Assert.Equal("free", Value(s, "Fee").Text);
        Assert.Equal("soon", Value(s, "When").Text);
    }

    [Fact]
    public void A_photos_field_shows_its_count_and_keeps_the_file_ids_for_the_card_picture()
    {
        var one = new string('a', 32);
        var two = new string('b', 32);
        var page = new PageDto
        {
            Sections = new() { new SectionDto { SectionId = 1, IsVisible = true, Fields = new()
            {
                new FieldDto { FieldId = 1, Name = "Photos", FieldType = "ImageUpload", EntityFieldName = "photos", IsActive = true, IsReadOnly = true },
            } } }
        };
        var data = new Dictionary<long, RuntimeSectionData> { [1] = new(false, Parse($$"""{"photos":"{{one}},{{two}}"}""")) };
        var s = RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto(), page), null, "Mobile", data).Sections[0];
        Assert.Equal("2 photos", Value(s, "Photos").Text);
        Assert.Equal($"{one},{two}", Value(s, "Photos").FileIds);

        var none = new Dictionary<long, RuntimeSectionData> { [1] = new(false, Parse("""{"photos":null}""")) };
        var empty = RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto(), page), null, "Mobile", none).Sections[0];
        Assert.Null(Value(empty, "Photos").FileIds);
        Assert.Equal(RuntimeDisplayFormat.Empty, Value(empty, "Photos").Text);
    }

    [Theory]
    [InlineData("tasks", "Mobile", "/app/tasks")]
    [InlineData("/admin/dashboard/", "Portal", "/app/admin/dashboard?platform=Portal")]
    [InlineData(null, "Mobile", null)]
    public void Links_stay_in_the_app_on_the_same_platform(string? route, string platform, string? expected)
        => Assert.Equal(expected, RuntimePageBuilder.Href(route, platform));

    [Fact]
    public void On_load_reads_the_first_get_call_and_ignores_the_rest()
    {
        var call = RuntimePageBuilder.OnLoadCall("""{"events":{"OnLoad":[{"action":"setValue"},{"action":"callApi","httpMethod":"POST","url":"/x"},{"action":"callApi","url":"/y","resultPath":"items","bindAs":"list"}]}}""");
        Assert.Equal(new RuntimeOnLoadCall("/y", "items", "list"), call);
        Assert.Null(RuntimePageBuilder.OnLoadCall("not json"));
        Assert.Null(RuntimePageBuilder.OnLoadCall("[]"));
        Assert.Null(RuntimePageBuilder.OnLoadCall(null));
    }


    /// <summary>Blazor refuses to draw a component with two catch-all parameters, which ends the user's session.</summary>
    [Fact]
    public void No_higgs_component_has_two_catch_all_parameters()
    {
        var broken = typeof(HiggsComponent).Assembly.GetTypes()
            .Where(t => typeof(Microsoft.AspNetCore.Components.IComponent).IsAssignableFrom(t))
            .Where(t => t.GetProperties().Count(p => p.GetCustomAttributes(typeof(Microsoft.AspNetCore.Components.ParameterAttribute), true)
                .Cast<Microsoft.AspNetCore.Components.ParameterAttribute>().Any(a => a.CaptureUnmatchedValues)) > 1)
            .Select(t => t.Name);
        Assert.Empty(broken);
    }

    // ---- form state (5.5)

    private static HiggsField Input(HiggsFieldType type, string name, string? value = null)
        => new() { FieldName = name, DisplayName = name, EntityFieldName = name.ToLowerInvariant(), FieldType = type, Value = value };

    private static HiggsDynamicPageModel Form(params HiggsField[] fields)
    {
        var model = new HiggsDynamicPageModel { Sections = { new HiggsDynamicSection { Cells = fields.Select(f => new HiggsDynamicCell { Field = f }).ToList() } } };
        model.MarkClean();
        return model;
    }

    [Fact]
    public void Form_values_are_typed_and_keyed_by_entity_field()
    {
        var model = Form(
            Input(HiggsFieldType.Number, "Visitors", "120"),
            Input(HiggsFieldType.Currency, "Charges", "1500.50"),
            Input(HiggsFieldType.Date, "From", "2026-12-24"),
            Input(HiggsFieldType.Time, "Quiet", "22:00"),
            Input(HiggsFieldType.ToggleSwitch, "Advance", "true"),
            Input(HiggsFieldType.CheckBoxMultiSelect, "Events", "a,b"),
            Input(HiggsFieldType.TextBox, "City", "Madurai"),
            Input(HiggsFieldType.TextBox, "Empty"));
        var read = RuntimeFormValues.Read(model);

        Assert.Empty(read.Invalid);
        Assert.Equal(120m, read.Values["visitors"]);
        Assert.Equal(1500.50m, read.Values["charges"]);
        Assert.Equal(new DateOnly(2026, 12, 24), read.Values["from"]);
        Assert.Equal(new TimeOnly(22, 0), read.Values["quiet"]);
        Assert.Equal(true, read.Values["advance"]);
        Assert.Equal(new[] { "a", "b" }, read.Values["events"]);
        Assert.Equal("Madurai", read.Values["city"]);
        Assert.Null(read.Values["empty"]);
    }

    [Fact]
    public void Values_that_are_not_their_type_are_named_and_left_out()
    {
        var read = RuntimeFormValues.Read(Form(Input(HiggsFieldType.Number, "Visitors", "lots"), Input(HiggsFieldType.Date, "From", "soon")));
        Assert.Equal(new[] { "Visitors", "From" }, read.Invalid);
        Assert.Empty(read.Values);
    }

    [Fact]
    public void A_form_is_dirty_only_while_a_value_differs_from_the_saved_one()
    {
        var city = Input(HiggsFieldType.TextBox, "City", "Madurai");
        var notes = Input(HiggsFieldType.TextArea, "Notes");
        var model = Form(city, notes);
        Assert.False(model.IsDirty);

        notes.Value = "";                 // focused and left empty
        Assert.False(model.IsDirty);

        city.Value = "Chennai";
        Assert.True(model.IsDirty);
        Assert.Equal(new[] { city }, model.ChangedFields);

        city.Value = "Madurai";           // typed back
        Assert.False(model.IsDirty);

        city.Value = "Chennai";
        model.MarkClean();                // saved
        Assert.False(model.IsDirty);
    }

    [Fact]
    public void A_built_page_starts_clean()
        => Assert.False(RuntimePageBuilder.Build(View().FindPage("apartments/add")!, "6", "Mobile").IsDirty);

    [Fact]
    public void A_loaded_record_fills_the_inputs_and_keeps_read_only_fields_as_values()
    {
        var page = new PageDto
        {
            Sections = new() { new SectionDto { SectionId = 1, IsVisible = true, Fields = new()
            {
                new FieldDto { FieldId = 1, Name = "Name", FieldType = "TextBox", EntityFieldName = "name", IsActive = true },
                new FieldDto { FieldId = 2, Name = "Starts", FieldType = "Date", EntityFieldName = "startsOn", IsActive = true },
                new FieldDto { FieldId = 3, Name = "Events", FieldType = "CheckBoxMultiSelect", EntityFieldName = "events", IsActive = true },
                new FieldDto { FieldId = 4, Name = "Visitors", FieldType = "Number", EntityFieldName = "visitors", IsActive = true },
                new FieldDto { FieldId = 5, Name = "Code", FieldType = "TextBox", EntityFieldName = "code", IsActive = true, IsReadOnly = true },
            } } }
        };
        var data = new Dictionary<long, RuntimeSectionData>
        {
            [1] = new(false, Parse("""{"name":"Green Park","startsOn":"2026-12-24T00:00:00Z","events":["a","b"],"visitors":120,"code":"GP-1"}"""))
        };
        var model = RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto(), page), null, "Mobile", data);
        var cells = model.Sections[0].Cells;

        Assert.Equal(new[] { "Green Park", "2026-12-24", "a,b", "120" }, cells.Take(4).Select(c => c.Field!.Value));
        Assert.Equal("GP-1", cells[4].Value!.Text);
        Assert.False(model.IsDirty);
        Assert.Equal(120m, RuntimeFormValues.Read(model).Values["visitors"]);
    }

    // View and edit apartment: the API saves ticked lists as comma-separated text, so the edit form reads it back as ticks.
    [Fact]
    public void Ticked_lists_saved_as_comma_text_come_back_as_ticks_in_the_edit_form()
    {
        var page = new PageDto
        {
            Sections = new() { new SectionDto { SectionId = 1, IsVisible = true, Fields = new()
            {
                new FieldDto { FieldId = 1, Name = "Events", FieldType = "CheckBoxMultiSelect", EntityFieldName = "supportedEventTypes", IsActive = true },
                new FieldDto { FieldId = 2, Name = "Amenities", FieldType = "MultiSelect", EntityFieldName = "availableAmenities", IsActive = true },
                new FieldDto { FieldId = 3, Name = "Households", FieldType = "Number", EntityFieldName = "totalHouseholds", IsActive = true },
            } } }
        };
        var data = new Dictionary<long, RuntimeSectionData>
        {
            [1] = new(false, Parse("""{"supportedEventTypes":"Weekend Event,Festival Event","availableAmenities":"Gym,Lift","totalHouseholds":120}"""))
        };
        var model = RuntimePageBuilder.Build(new RuntimePageRef(new FeatureDto(), page), null, "Mobile", data);
        var values = RuntimeFormValues.Read(model).Values;

        Assert.Equal(new[] { "Weekend Event", "Festival Event" }, (string[])values["supportedEventTypes"]!);
        Assert.Equal(new[] { "Gym", "Lift" }, (string[])values["availableAmenities"]!);
        Assert.Equal(120m, values["totalHouseholds"]);
        Assert.False(model.IsDirty);
    }


    // ---- view-only pages (5.6)

    [Fact]
    public void A_view_only_page_keeps_its_layout_locks_its_inputs_and_has_no_save()
    {
        var page = View().FindPage("apartments/add")!;
        var editable = RuntimePageBuilder.Build(page, "6", "Mobile");
        var viewOnly = RuntimePageBuilder.Build(page, "6", "Mobile", canEdit: false);

        Assert.True(editable.CanSave);
        Assert.False(viewOnly.CanSave);
        Assert.Equal(Higgs.Blazor.HiggsActionType.View, viewOnly.Action);
        Assert.Equal(editable.Sections.Select(s => s.Cells.Count), viewOnly.Sections.Select(s => s.Cells.Count));
        Assert.All(viewOnly.Sections.SelectMany(s => s.Cells).Select(c => c.Field).OfType<HiggsField>(), f => Assert.True(f.IsReadOnly));
    }

    // ---- opening an address

    private static (RuntimePageLoader Loader, FakeApi Api, FakeSession Session, FakePublic Public) Loader(RuntimeView? view)
    {
        var api = new FakeApi();
        var session = new FakeSession { View = view };
        var pub = new FakePublic();
        return (new RuntimePageLoader(api, session, pub), api, session, pub);
    }

    [Fact]
    public async Task Opens_the_landing_page_when_no_route_is_given()
    {
        var load = await Loader(View()).Loader.LoadAsync(null, "Mobile", true, "/app");
        Assert.Equal("Home", load.Page!.Title);
    }

    [Fact]
    public async Task Sections_that_share_an_address_share_one_call()
    {
        var x = Loader(View());
        await x.Loader.LoadAsync("home/field-partner", "Mobile", true, null);
        Assert.NotEmpty(x.Api.Calls);
        Assert.Equal(x.Api.Calls.Distinct(StringComparer.OrdinalIgnoreCase).Count(), x.Api.Calls.Count);
    }

    [Fact]
    public async Task A_failed_data_call_still_opens_the_page()
    {
        var x = Loader(View());
        x.Api.Status = ProductApiStatus.Failed;
        var load = await x.Loader.LoadAsync("home/field-partner", "Mobile", true, null);
        Assert.Null(load.Error);
        Assert.Contains(load.Page!.Sections, s => s.IsList && s.Items.Count == 0);
        Assert.Equal(5, load.Page!.Sections.Count(s => s.Error != null)); // each section with OnLoad says it couldn't load; the static one doesn't
    }

    // ---- route parameters (6.4)

    // The snapshot plus "tasks/{id}": one section that loads the task named in the address.
    private static RuntimeView ViewWithDetailPage(string route = "tasks/{id}")
    {
        var context = Read<ApplicationRuntimeContextDto>("context.field-partner.mobile.json");
        var snapshot = Read<ApplicationContextSnapshotDto>("snapshot.org1.json");
        var feature = snapshot.Features.First(f => f.Pages.Any(p => p.Route == "tasks"));
        var detail = JsonSerializer.Deserialize<PageDto>(JsonSerializer.Serialize(feature.Pages.First(p => p.Route == "tasks"), Json), Json)!;
        detail.Route = route;
        detail.Key = "";
        detail.Name = "Task details";
        detail.Sections = detail.Sections.Take(1).ToList();
        detail.Sections[0].WorkflowJson = """{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/partnertask/{{Route.id}}","httpMethod":"GET","bindAs":"object"}]}}""";
        feature.Pages.Add(detail);
        return new RuntimeView("Mobile", context, snapshot);
    }

    [Fact]
    public async Task An_address_with_an_id_opens_its_page_and_the_id_fills_the_data_call()
    {
        var x = Loader(ViewWithDetailPage());
        var load = await x.Loader.LoadAsync("tasks/7", "Mobile", true, "/app/tasks/7");

        Assert.Null(load.Error);
        Assert.Equal("Task details", load.Page!.Title);
        Assert.Contains("api/product/partnertask/7", x.Api.Calls);
    }

    [Fact]
    public void Fixed_routes_win_over_routes_with_parameters()
    {
        var view = ViewWithDetailPage();
        Assert.Equal("tasks/add", view.MatchPage("tasks/add", out var none)!.Page.Route);
        Assert.Empty(none);
        Assert.Equal("tasks", view.MatchPage("/tasks/", out _)!.Page.Route);

        var detail = view.MatchPage("TASKS/a%20b", out var values)!;
        Assert.Equal("tasks/{id}", detail.Page.Route);
        Assert.Equal("a b", values["ID"]);

        Assert.Null(view.MatchPage("tasks/7/edit", out _));        // a different number of segments
        Assert.Null(view.MatchPage("tasks/{id}", out _));          // the template itself isn't an address
    }

    [Theory]
    [InlineData("tasks/{id}", "tasks/7", true)]
    [InlineData("tasks/{id}/notes/{noteId}", "tasks/7/notes/3", true)]
    [InlineData("tasks/{id}/notes/{noteId}", "tasks/7/files/3", false)]
    [InlineData("tasks/task-{id}", "tasks/task-7", false)]          // braces must fill a whole segment
    [InlineData("tasks/{id}/{id}", "tasks/7/8", false)]             // a name used twice
    public void Route_templates(string template, string route, bool matches)
    {
        var t = RuntimeRouteTemplate.TryParse(template);
        Assert.Equal(matches, t != null && t.TryMatch(route, out _));
    }

    [Fact]
    public void Route_values_fill_templates_before_query_values()
    {
        var values = RuntimeTemplateValues.For("/app/tasks/7?id=9&tab=notes", "u-1", DateTimeOffset.UtcNow)
            with { Route = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["id"] = "7" } };
        Assert.Equal("t/7/notes/9", RuntimeUrlTemplate.Resolve("t/{{Route.id}}/{{Route.tab}}/{{Query.id}}", values, out _));
    }

    // ---- OnLoad (6.1)

    private static RuntimeView ViewWithWorkflow(string route, string workflowJson)
    {
        var context = Read<ApplicationRuntimeContextDto>("context.field-partner.mobile.json");
        var snapshot = Read<ApplicationContextSnapshotDto>("snapshot.org1.json");
        var page = snapshot.Features.SelectMany(f => f.Pages).First(p => p.Route == route);
        page.Sections = page.Sections.Take(1).ToList();
        page.Sections[0].WorkflowJson = workflowJson;
        return new RuntimeView("Mobile", context, snapshot);
    }

    [Fact]
    public async Task Several_steps_fill_one_section_and_templates_come_from_the_address()
    {
        var view = ViewWithWorkflow("tasks", """{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/partnertask/mine?status={{Query.status}}","bindAs":"list"},{"action":"callApi","url":"/api/product/partnertask/shared","bindAs":"list"},{"action":"setValue","field":"x"}]}}""");
        var x = Loader(view);
        x.Api.Bodies["api/product/partnertask/mine?status=Pending"] = """[{"title":"Flyers"}]""";
        x.Api.Bodies["api/product/partnertask/shared"] = """[{"title":"Booth"},{"title":"Walk"}]""";

        var load = await x.Loader.LoadAsync("tasks", "Mobile", true, "/app/tasks?status=Pending");

        var section = Assert.Single(load.Page!.Sections);
        Assert.Null(section.Error);
        Assert.Equal(new[] { "Flyers", "Booth", "Walk" }, section.Items.Select(r => r[0].Value!.Text));
    }

    [Fact]
    public async Task A_value_the_address_does_not_give_is_named_and_nothing_is_called()
    {
        var x = Loader(ViewWithWorkflow("tasks", """{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/partnertask/{{Route.id}}","bindAs":"list"}]}}"""));
        var load = await x.Loader.LoadAsync("tasks", "Mobile", true, "/app/tasks");

        Assert.Contains("Route.id", Assert.Single(load.Page!.Sections).Error);
        Assert.Empty(x.Api.Calls);
    }

    [Fact]
    public async Task Only_the_failing_section_says_so()
    {
        var x = Loader(View());
        x.Api.Failing.Add("api/product/partnertask/mine");
        var load = await x.Loader.LoadAsync("tasks", "Mobile", true, "/app/tasks");
        Assert.NotNull(Assert.Single(load.Page!.Sections).Error);

        var home = await Loader(View()).Loader.LoadAsync("home/field-partner", "Mobile", true, "/app");
        Assert.All(home.Page!.Sections, s => Assert.Null(s.Error));
    }

    [Fact]
    public async Task Leaving_the_page_stops_its_data_calls()
    {
        var x = Loader(View());
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => x.Loader.LoadAsync("home/field-partner", "Mobile", true, "/app", cts.Token));
        Assert.Empty(x.Api.Calls);
    }

    [Theory]
    [InlineData("/x/{{Today}}", "/x/2026-12-22")]                     // 20:00 UTC on the 21st is the 22nd in India
    [InlineData("/x?at={{Now}}", "/x?at=2026-12-21T20%3A00%3A00Z")]
    [InlineData("/x/{{User.id}}", "/x/u-1")]
    [InlineData("/x?q={{Query.q}}", "/x?q=a%20b")]
    [InlineData("/x/{{ Route.id }}", "/x/7")]
    [InlineData("/x/{{Query.none}}", null)]
    [InlineData("/x/{{Unknown}}", null)]
    [InlineData("/plain", "/plain")]
    public void Url_templates(string url, string? expected)
    {
        var values = RuntimeTemplateValues.For("/app/x?q=a+b&id=7", "u-1", new DateTimeOffset(2026, 12, 21, 20, 0, 0, TimeSpan.Zero));
        Assert.Equal(expected, RuntimeUrlTemplate.Resolve(url, values, out var missing));
        Assert.Equal(expected == null, missing != null);
    }

    [Fact]
    public void Objects_from_several_steps_merge_with_later_values_winning()
    {
        var merged = RuntimePageBuilder.Combine(new[] { Parse("""{"a":1,"b":2}"""), Parse("""{"b":3,"c":4}""") }, isList: false)!.Value;
        Assert.Equal("""{"a":1,"b":3,"c":4}""", merged.GetRawText());
    }

    [Fact]
    public async Task Unknown_and_forbidden_pages_say_so()
    {
        var loader = Loader(View()).Loader;
        Assert.Contains("isn't in the published snapshot", (await loader.LoadAsync("no/such", "Mobile", true, null)).Error);
        var unknown = await loader.LoadAsync("no/such", "Mobile", true, null);
        Assert.False(unknown.Forbidden);
        Assert.True(unknown.SignedIn); // offers the user's home page, not the sign-in page
        var forbidden = await loader.LoadAsync("brand/dashboard", "Mobile", true, null);
        Assert.True(forbidden.Forbidden);
        Assert.True(forbidden.SignedIn);
        Assert.Contains("access", forbidden.Error);
    }

    [Fact]
    public async Task The_loader_opens_view_only_pages_without_save()
    {
        var loader = Loader(View()).Loader;
        Assert.False((await loader.LoadAsync("home/field-partner", "Mobile", true, null)).Page!.CanSave);
        Assert.True((await loader.LoadAsync("apartments/add", "Mobile", true, null)).Page!.CanSave);
    }

    [Fact]
    public async Task Prerendering_waits_instead_of_sending_the_user_to_sign_in()
        => Assert.True((await Loader(null).Loader.LoadAsync("tasks", "Mobile", false, null)).IsPending);

    [Fact]
    public async Task Signed_out_opens_public_pages_and_sends_the_rest_to_sign_in()
    {
        var x = Loader(null);
        x.Session.Error = new RuntimeLoadError(ProductApiStatus.Unauthorized, "Please sign in", 401);
        x.Public.View = RuntimeView.ForPublic("Mobile", Read<ApplicationContextSnapshotDto>("snapshot.public.org1.json"));

        Assert.NotNull((await x.Loader.LoadAsync("onboarding/role", "Mobile", true, "/app/onboarding/role")).Page);
        var tasks = await x.Loader.LoadAsync("tasks", "Mobile", true, "/app/tasks");
        Assert.Equal(RuntimeFailure.PathFor(RuntimeFailureKind.SignedOut, "/app/tasks"), tasks.RedirectTo);
    }

    [Fact]
    public async Task A_pages_only_product_signs_in_from_its_public_landing_page()
    {
        // 8.5: a product with no sign-in page of its own at "/" opens the public snapshot's landing page at /app.
        var api = new FakeApi();
        var session = new FakeSession { View = null, Error = new RuntimeLoadError(ProductApiStatus.Unauthorized, "Please sign in", 401) };
        var pub = new FakePublic { View = RuntimeView.ForPublic("Mobile", Read<ApplicationContextSnapshotDto>("snapshot.public.org1.json")) };
        var loader = new RuntimePageLoader(api, session, pub, signIn: new RuntimeSignInOptions { SignInFromPublicPages = true });

        var landing = await loader.LoadAsync(null, "Mobile", true, "/app");
        Assert.NotNull(landing.Page);
        Assert.Null(landing.RedirectTo);
        Assert.NotNull((await loader.LoadAsync("onboarding/role", "Mobile", true, "/app/onboarding/role")).Page);
        // A signed-in page says "please sign in" instead of going to "/" (which would come straight back to /app).
        Assert.Equal("/app-problem/signedout", (await loader.LoadAsync("tasks", "Mobile", true, "/app/tasks")).RedirectTo);
    }

    [Fact]
    public async Task A_product_made_in_studio_sends_a_signed_out_visit_to_its_runtime_sign_in_and_back()
    {
        var api = new FakeApi();
        var session = new FakeSession { View = null, Error = new RuntimeLoadError(ProductApiStatus.Unauthorized, "Please sign in", 401) };
        var pub = new FakePublic { View = RuntimeView.ForPublic("Mobile", Read<ApplicationContextSnapshotDto>("snapshot.public.org1.json")) };
        var loader = new RuntimePageLoader(api, session, pub, signIn: new RuntimeSignInOptions { SignInFromPublicPages = true, SignInPath = "/signin" });

        Assert.Equal("/signin?returnUrl=%2Fapp%2Ftasks", (await loader.LoadAsync("tasks", "Mobile", true, "/app/tasks")).RedirectTo);
    }

    [Fact]
    public async Task A_product_with_its_own_sign_in_page_still_goes_there_from_app()
    {
        var x = Loader(null);
        x.Session.Error = new RuntimeLoadError(ProductApiStatus.Unauthorized, "Please sign in", 401);
        x.Public.View = RuntimeView.ForPublic("Mobile", Read<ApplicationContextSnapshotDto>("snapshot.public.org1.json"));

        Assert.Equal("/", (await x.Loader.LoadAsync(null, "Mobile", true, "/app")).RedirectTo);
    }


    // ---- List rows (6.3)

    private const string TaskRows = """[{"id":5,"title":"Flyers","status":"Pending"},{"id":6,"title":"Booth","status":"Completed"}]""";

    private const string TaskWorkflow = """{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/partnertask/mine","bindAs":"list"}],"OnRowClick":[{"action":"navigate","route":"tasks/detail?id={{Row.id}}"}]},"rowActions":[{"key":"done","label":"Mark done","httpMethod":"PATCH","url":"/api/product/partnertask/{{Row.id}}/status","body":{"status":"Completed","id":"{{Row.id}}","by":"{{User.id}}"},"confirm":"Mark this task done?","hideWhen":{"status":"Completed"}},{"label":"Broken","httpMethod":"GET","url":"/x"}],"list":{"search":true}}""";

    private static async Task<HiggsDynamicSection> TaskList(string context = "context.field-partner.mobile.json", string platform = "Mobile")
    {
        var view = ViewWithWorkflow("tasks", TaskWorkflow);
        var x = Loader(new RuntimeView(platform, Read<ApplicationRuntimeContextDto>(context), view.Snapshot));
        x.Api.Bodies["api/product/partnertask/mine"] = TaskRows;
        var load = await x.Loader.LoadAsync("tasks", platform, true, "/app/tasks");
        return Assert.Single(load.Page!.Sections);
    }

    [Fact]
    public async Task Rows_open_their_detail_and_get_their_own_buttons()
    {
        var list = await TaskList();

        Assert.Equal(new[] { "/app/tasks/detail?id=5", "/app/tasks/detail?id=6" }, list.ItemHrefs);
        var done = Assert.Single(list.ItemActions[0]);          // the GET "action" isn't a valid row action
        Assert.Equal(("PATCH", "/api/product/partnertask/5/status", "Mark this task done?"), (done.Method, done.Url, done.Confirm));
        using var body = JsonDocument.Parse(done.BodyJson!);
        Assert.Equal("Completed", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Number, body.RootElement.GetProperty("id").ValueKind); // "{{Row.id}}" keeps the row's type
        Assert.False(string.IsNullOrEmpty(body.RootElement.GetProperty("by").GetString()));
        Assert.Empty(list.ItemActions[1]);                       // already Completed: hidden
        Assert.True(list.Searchable);
        Assert.True(list.Refreshable);
    }

    [Fact]
    public async Task View_only_lists_get_no_buttons_but_still_open_rows()
    {
        var context = Read<ApplicationRuntimeContextDto>("context.field-partner.mobile.json");
        context.PermissionModel.Permissions = context.PermissionModel.Permissions.Where(p => !p.EndsWith(".edit")).ToHashSet();
        var view = new RuntimeView("Mobile", context, ViewWithWorkflow("tasks", TaskWorkflow).Snapshot);
        var x = Loader(view);
        x.Api.Bodies["api/product/partnertask/mine"] = TaskRows;
        var list = Assert.Single((await x.Loader.LoadAsync("tasks", "Mobile", true, "/app/tasks")).Page!.Sections);

        Assert.All(list.ItemActions, a => Assert.Empty(a));
        Assert.Equal(2, list.ItemHrefs.Count(h => h != null));
    }

    [Fact]
    public void Row_links_keep_the_portal_and_skip_rows_without_the_value()
    {
        var rules = RuntimeListRules.Parse(TaskWorkflow);
        var values = RuntimeTemplateValues.For("/app/tasks", "u-1", DateTimeOffset.UtcNow);
        Assert.Null(rules.RowHref(Parse("""{"title":"no id"}"""), values));
        Assert.Empty(rules.ActionsFor(Parse("""{"title":"no id"}"""), values));
        Assert.Same(RuntimeListRules.None, RuntimeListRules.Parse("not json"));
        Assert.Null(RuntimeListRules.Parse(null).Search);
    }

    [Fact]
    public async Task Lists_without_rules_are_plain_and_search_shows_for_long_lists()
    {
        var x = Loader(ViewWithWorkflow("tasks", """{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/partnertask/mine","bindAs":"list"}]}}"""));
        x.Api.Bodies["api/product/partnertask/mine"] = "[" + string.Join(",", Enumerable.Range(1, 6).Select(i => $$"""{"id":{{i}}}""")) + "]";
        var list = Assert.Single((await x.Loader.LoadAsync("tasks", "Mobile", true, "/app/tasks")).Page!.Sections);

        Assert.All(list.ItemHrefs, h => Assert.Null(h));
        Assert.All(list.ItemActions, a => Assert.Empty(a));
        Assert.True(list.Searchable); // 6 rows
    }

    [Fact]
    public async Task An_empty_list_says_what_the_metadata_asks_or_names_its_records_in_words()
    {
        var x = Loader(ViewWithWorkflow("tasks", """{"events":{"OnLoad":[{"action":"callApi","url":"/api/product/partnertask/mine","bindAs":"list"}]},"list":{"emptyText":"No task locations today"}}"""));
        x.Api.Bodies["api/product/partnertask/mine"] = "[]";
        var list = Assert.Single((await x.Loader.LoadAsync("tasks", "Mobile", true, "/app/tasks")).Page!.Sections);
        Assert.Equal("No task locations today", list.EmptyText);

        Assert.Equal("No partner tasks yet", RuntimePageBuilder.DefaultEmptyText("PartnerTask"));
        Assert.Equal("No field partners yet", RuntimePageBuilder.DefaultEmptyText("FieldPartner"));
        Assert.Equal("No apartments yet", RuntimePageBuilder.DefaultEmptyText("Apartments"));
        Assert.Equal("No categories yet", RuntimePageBuilder.DefaultEmptyText("Category"));
        Assert.Equal("No records yet", RuntimePageBuilder.DefaultEmptyText(null));
    }
    private sealed class FakeApi : IProductApiClient
    {
        public ProductApiStatus Status = ProductApiStatus.Ok;
        public readonly List<string> Calls = new();
        /// <summary>Bodies by path (without the leading slash); other paths return {}.</summary>
        public readonly Dictionary<string, string> Bodies = new(StringComparer.OrdinalIgnoreCase);
        public readonly HashSet<string> Failing = new(StringComparer.OrdinalIgnoreCase);
        public bool IsConfigured => true;
        public string WithProduct(string path) => path;
        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Calls.Add(path);
            if (Status != ProductApiStatus.Ok || Failing.Contains(path)) return Task.FromResult(new ProductApiResult<T>(ProductApiStatus.Failed));
            return Task.FromResult(new ProductApiResult<T>(Status, (T)(object)Parse(Bodies.TryGetValue(path, out var b) ? b : "{}")));
        }
        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class FakeSession : IRuntimeSession
    {
        public RuntimeView? View;
        public RuntimeLoadError? Error;
        public RuntimeSessionStatus StatusOf(string platform) => View != null ? RuntimeSessionStatus.Ready : RuntimeSessionStatus.Failed;
        public RuntimeLoadError? ErrorOf(string platform) => Error;
        public RuntimeView? ViewOf(string platform) => View;
        public Task<RuntimeView?> EnsureLoadedAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult(View);
        public void Reset() { }
        public Task<RuntimeSnapshotChange?> CheckForUpdateAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult<RuntimeSnapshotChange?>(null);
        public event Action? Changed { add { } remove { } }
        public event Action<RuntimeSnapshotChange>? SnapshotChanged { add { } remove { } }
    }

    private sealed class FakePublic : IPublicRuntime
    {
        public RuntimeView? View;
        public Task<RuntimeView?> GetAsync(string platform, CancellationToken cancellationToken = default) => Task.FromResult(View);
        public Task<RuntimePageRef?> FindPageAsync(string platform, string? route, CancellationToken cancellationToken = default) => Task.FromResult(View?.FindOpenPage(route));
    }
}
