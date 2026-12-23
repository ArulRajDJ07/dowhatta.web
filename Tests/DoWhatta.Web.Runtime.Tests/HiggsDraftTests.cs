using Higgs.Blazor;
using Higgs.Blazor.Common;
using Xunit;

namespace DoWhatta.Web.Runtime.Tests;

/// <summary>Task 8.2: unsaved values survive a dropped connection, except secrets.</summary>
public class HiggsDraftTests
{
    private static (HiggsDynamicPageModel model, HiggsField title, HiggsField notes, HiggsField password) Page()
    {
        var title = new HiggsField { PageFieldId = 1, EntityFieldName = "Title", FieldType = HiggsFieldType.TextBox, Value = "Paint" };
        var notes = new HiggsField { PageFieldId = 2, EntityFieldName = "", FieldType = HiggsFieldType.TextArea };
        var password = new HiggsField { PageFieldId = 3, EntityFieldName = "Password", FieldType = HiggsFieldType.Password };
        var model = new HiggsDynamicPageModel
        {
            Title = "Edit task",
            Sections = { new HiggsDynamicSection { Cells = { new() { Field = title }, new() { Field = notes }, new() { Field = password } } } }
        };
        model.MarkClean();
        return (model, title, notes, password);
    }

    [Fact]
    public void Nothing_is_kept_while_nothing_is_changed()
    {
        var (model, _, _, _) = Page();
        Assert.Empty(HiggsDraft.Capture(model));
    }

    [Fact]
    public void Only_changed_fields_are_kept_by_name_or_id()
    {
        var (model, title, notes, _) = Page();
        title.Value = "Paint the gate";
        notes.Value = "Use green";

        var draft = HiggsDraft.Capture(model);

        Assert.Equal(2, draft.Count);
        Assert.Equal("Paint the gate", draft["title"]);
        Assert.Equal("Use green", draft["#2"]);
    }

    [Fact]
    public void Passwords_are_never_kept()
    {
        var (model, _, _, password) = Page();
        password.Value = "secret";
        Assert.Empty(HiggsDraft.Capture(model));
        Assert.Equal(0, HiggsDraft.Apply(model, new Dictionary<string, string?> { ["Password"] = "secret" }));
        Assert.Equal("secret", password.Value); // untouched by the draft, still what was typed
    }

    [Fact]
    public void A_kept_draft_fills_a_freshly_loaded_page()
    {
        var (before, title, notes, _) = Page();
        title.Value = "Paint the gate";
        notes.Value = "Use green";
        var draft = HiggsDraft.Capture(before);

        var (after, title2, notes2, _) = Page();
        var filled = HiggsDraft.Apply(after, draft);

        Assert.Equal(2, filled);
        Assert.Equal("Paint the gate", title2.Value);
        Assert.Equal("Use green", notes2.Value);
        Assert.True(after.IsDirty);
    }

    [Fact]
    public void An_empty_or_missing_draft_changes_nothing()
    {
        var (model, title, _, _) = Page();
        Assert.Equal(0, HiggsDraft.Apply(model, null));
        Assert.Equal(0, HiggsDraft.Apply(model, new Dictionary<string, string?>()));
        Assert.Equal(0, HiggsDraft.Apply(model, new Dictionary<string, string?> { ["Unknown"] = "x" }));
        Assert.Equal("Paint", title.Value);
        Assert.False(model.IsDirty);
    }

    [Fact]
    public void Read_only_fields_are_not_filled()
    {
        var (model, title, _, _) = Page();
        title.IsReadOnly = true;
        Assert.Equal(0, HiggsDraft.Apply(model, new Dictionary<string, string?> { ["Title"] = "Changed" }));
        Assert.Equal("Paint", title.Value);
    }
}
