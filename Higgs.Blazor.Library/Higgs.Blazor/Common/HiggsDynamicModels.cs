using System.Collections.Generic;
using System.Linq;

namespace Higgs.Blazor.Common
{
    // Render models for pages built from metadata. They carry no product or API types: each product maps its own
    // metadata into them (for DoWhatta: the published runtime snapshot, RuntimePageBuilder) and HiggsDynamicPage draws them.

    /// <summary>A read-only value, already formatted for showing.</summary>
    public class HiggsDisplayValue
    {
        public string Label { get; set; } = string.Empty;
        /// <summary>The text to show; null shows a dash.</summary>
        public string? Text { get; set; }
        public HiggsFieldType FieldType { get; set; } = HiggsFieldType.Label;
        /// <summary>A number shown large above its label (e.g. "Completed 3").</summary>
        public bool IsStat { get; set; }
        /// <summary>For ProgressBar: 0-100.</summary>
        public double Percent { get; set; }
        /// <summary>For Button and Link: where it goes; null when the metadata names no page.</summary>
        public string? Href { get; set; }
        /// <summary>For a tile: which way its number moved, "up", "down" or "flat" (metadata optionsJson "trend": a path in the record); null for none.</summary>
        public string? Trend { get; set; }
        /// <summary>For a tile with a trend: the change to show beside the arrow, e.g. "+3" (optionsJson "trendText"); null for the arrow alone.</summary>
        public string? TrendText { get; set; }
        /// <summary>For Button and Link: a Font Awesome class for the icon drawn with it (a tile), or null.</summary>
        public string? Icon { get; set; }
        /// <summary>The colour of this value as a status: success, warning, danger, info, or null for none.</summary>
        public string? Tone { get; set; }
        /// <summary>The field's placeholder; a Greeting shows it when the value is missing. Other section types show a dash.</summary>
        public string? Placeholder { get; set; }
        /// <summary>For a file or image field: the ids of the uploaded files, comma-separated (Text says how many).</summary>
        public string? FileIds { get; set; }
        /// <summary>The field this value shows (its entityFieldName, else its name), so a render condition can read it as {{Fields.Key}}.</summary>
        public string? Key { get; set; }
        /// <summary>The loaded value as text, before formatting (null when there is no record or no value).</summary>
        public string? Raw { get; set; }
        /// <summary>The field's render condition: a label or link whose condition is false is left out of the page.</summary>
        public string? RenderConditionExpression { get; set; }
    }

    /// <summary>
    /// How a section is drawn. The numbers are the metadata's layoutTemplate values, so never renumber them;
    /// no number, or one this version doesn't know, is a Card.
    /// </summary>
    public enum HiggsSectionTemplate
    {
        /// <summary>A titled card (the default).</summary>
        Card = 1,
        /// <summary>The title and content straight on the page, without a card.</summary>
        Plain = 2,
        /// <summary>A list as a table with a heading row; scrolls sideways on a phone. Other sections draw as a Card.</summary>
        Table = 3,
        /// <summary>A card whose content opens and closes from its title.</summary>
        Collapsible = 4,
        /// <summary>A greeting with no card: the first value large after its label (e.g. "Hi, Ramesh"), the description under it. Drawn in place of the page title when it is the first section.</summary>
        Greeting = 5,
        /// <summary>A card that stands out: two counts read as a fraction ("6 / 10 Tasks") and a progress value as a ring.</summary>
        Highlight = 6,
        /// <summary>Buttons as icon tiles, two to a row.</summary>
        Tiles = 7,
        /// <summary>A list with each record on its own card: the first value as its title, the rest on one line, a status as a badge.</summary>
        Cards = 8,
        /// <summary>A person: the first value as the name under a round picture of their initials, the description under it, the other values as label and value rows.</summary>
        Profile = 9,
        /// <summary>A list drawn as a calendar heatmap: each row's first value is a date (yyyy-MM-dd), the second a count, the optional third the words for the day.</summary>
        Heatmap = 10,
        /// <summary>A list drawn as a horizontal strip of day chips: each row's first value is the chip's text ("Tue 29 Dec"), the value with a status colour (an options list with a Style) tints it and gives its words, and an optional further value is a small note under it.</summary>
        Strip = 11,
    }

    /// <summary>One place in a section's grid: an editable field or a read-only value.</summary>
    public class HiggsDynamicCell
    {
        public int Row { get; set; }
        /// <summary>Grid width on a wide screen, 1-12.</summary>
        public int Width { get; set; } = 12;
        /// <summary>
        /// Grid width on a phone: inputs take the whole row; values and buttons go two to a row when they are
        /// half a row or narrower.
        /// </summary>
        public int PhoneWidth => Field == null && Width <= 6 ? 6 : 12;
        /// <summary>The bootstrap column classes for both widths.</summary>
        public string ColumnClass => $"col-{PhoneWidth} col-md-{System.Math.Clamp(Width, 1, 12)}";
        /// <summary>Set for an input, drawn by HiggsFormBuilder.</summary>
        public HiggsField? Field { get; set; }
        /// <summary>Set for a read-only value.</summary>
        public HiggsDisplayValue? Value { get; set; }
    }

    /// <summary>A titled part of a page: the cells of one record or form, or a list of records.</summary>
    public class HiggsDynamicSection
    {
        public long SectionId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public HiggsSectionTemplate Template { get; set; } = HiggsSectionTemplate.Card;

        /// <summary>One record or form: its cells. Empty for a list.</summary>
        public List<HiggsDynamicCell> Cells { get; set; } = new();

        /// <summary>True when the section shows a list of records (Items).</summary>
        public bool IsList { get; set; }
        /// <summary>List: the cells of each record.</summary>
        public List<List<HiggsDynamicCell>> Items { get; set; } = new();
        /// <summary>List: the column names, shown when there are no records.</summary>
        public List<string> Columns { get; set; } = new();
        /// <summary>List: shown when there are no records, e.g. "No tasks yet".</summary>
        public string? EmptyText { get; set; }

        /// <summary>Shown as a card's title when its title value is blank (metadata list.untitledText); null shows the usual dash.</summary>
        public string? UntitledText { get; set; }

        /// <summary>Why the section's data couldn't load; shown in the section in place of its content.</summary>
        public string? Error { get; set; }

        /// <summary>For a list with a Map field: one pin per row, drawn on one map above the list.</summary>
        public List<Higgs.Blazor.Components.Platform.Mobile.HiggsMapMarker> Markers { get; set; } = new();

        /// <summary>The list has no columns besides the map, so only the map is drawn.</summary>
        public bool MapOnly { get; set; }

        /// <summary>For a list: where a tap on each item goes (null = nowhere), by item index.</summary>
        public List<string?> ItemHrefs { get; set; } = new();

        /// <summary>For a list: each item's buttons, by item index.</summary>
        public List<List<HiggsItemAction>> ItemActions { get; set; } = new();

        /// <summary>For a list: tabs above it that each show some of the items, e.g. Today · Upcoming · Completed; empty for none.</summary>
        public List<HiggsListTab> Tabs { get; set; } = new();

        /// <summary>For a list: drop-down filters above it, each offering the values one field holds (metadata "list.filters"); empty for none.</summary>
        public List<HiggsListFilter> Filters { get; set; } = new();

        /// <summary>For a list: detail lines on each card under its title, each naming the value keys it joins and an icon
        /// (metadata "list.lines"); empty keeps the single line of values.</summary>
        public List<HiggsCardLine> Lines { get; set; } = new();

        /// <summary>For a list: show a search box that filters the items.</summary>
        public bool Searchable { get; set; }

        /// <summary>For a list whose items come from the API: show a refresh button.</summary>
        public bool Refreshable { get; set; }

        /// <summary>A link beside the title, e.g. "View all" to the full list; null for none.</summary>
        public string? LinkLabel { get; set; }
        public string? LinkHref { get; set; }
        /// <summary>Draw the link as a button (metadata "list.viewAll.style": "button"), e.g. an Add button beside the title. Off by default.</summary>
        public bool LinkAsButton { get; set; }

        /// <summary>Extra CSS classes for the section, from metadata ("section.cssClass"), so a product can style one section; null for none.</summary>
        public string? CssClass { get; set; }

        /// <summary>On wide screens, half the page width (metadata "section.width": "half"), so two sections sit side by side.</summary>
        public bool Half { get; set; }

        /// <summary>With <see cref="Half"/>, how many rows of half sections it spans beside it ("section.rows"); 1 by default.</summary>
        public int Rows { get; set; } = 1;
    }

    /// <summary>One link in a <c>HiggsSideRail</c>: its label, icon class, address and whether it is the page shown now.</summary>
    public sealed record HiggsSideRailItem(string Name, string? Icon, string Href, bool IsActive);

    /// <summary>One link in the top bar of a wide screen (see HiggsTopBar).</summary>
    public sealed record HiggsTopBarItem(string Name, string? Icon, string Href, bool IsActive);

    /// <summary>One tab over a list: its label and the items (by index) it shows.</summary>
    public class HiggsListTab
    {
        public string Label { get; set; } = string.Empty;
        public List<int> Items { get; set; } = new();
    }

    /// <summary>A drop-down filter over a list: its label and, for each value it offers, the items (by index) holding it.</summary>
    public class HiggsListFilter
    {
        public string Label { get; set; } = string.Empty;
        public List<HiggsListFilterOption> Options { get; set; } = new();
    }

    public class HiggsListFilterOption
    {
        public string Value { get; set; } = string.Empty;
        public List<int> Items { get; set; } = new();
    }

    /// <summary>One detail line on a list card: the value keys it joins and its Font Awesome icon name (null for none).</summary>
    public sealed record HiggsCardLine(List<string> Keys, string? Icon);

    /// <summary>A detail line as a card shows it: its icon name (null for none) and its text.</summary>
    public sealed record HiggsItemLine(string? Icon, string Text);

    /// <summary>A button on one list item: the request it sends, already filled in for that item.</summary>
    public class HiggsItemAction
    {
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Method { get; set; } = "POST";
        public string Url { get; set; } = string.Empty;
        public string? BodyJson { get; set; }
        /// <summary>Asked before sending; null sends straight away.</summary>
        public string? Confirm { get; set; }
        /// <summary>"success" (green), "danger" (red), or null for the usual button; the colours come from the theme.</summary>
        public string? Style { get; set; }
        /// <summary>For a link button: the address it opens (https, tel or geo only; already checked). Empty for a button that sends a request.</summary>
        public string? Href { get; set; }
    }

    public class HiggsDynamicPageModel
    {
        public string Title { get; set; } = string.Empty;
        public string? Subtitle { get; set; }
        public List<HiggsDynamicSection> Sections { get; set; } = new();

        /// <summary>The editable fields on the page, in order.</summary>
        public IEnumerable<HiggsField> EditableFields
            => Sections.SelectMany(s => s.Cells).Select(c => c.Field).OfType<HiggsField>().Where(f => !f.IsReadOnly);

        /// <summary>
        /// Fill the form one section at a time, with the steps shown above it and Continue under it (Save on the last step).
        /// Only for a page that can be saved and has more than one section.
        /// </summary>
        public bool Stepped { get; set; }

        /// <summary>View for a page the user may only look at; Edit (the default) when they may change it.</summary>
        public HiggsActionType Action { get; set; } = HiggsActionType.Edit;

        /// <summary>
        /// Decides whether a field shows (its render condition); null shows every field. Checked on every render, so a
        /// field can appear or hide as other values change.
        /// </summary>
        public System.Func<HiggsField, bool>? FieldCondition { get; set; }

        /// <summary>Checks one field's value (null when fine). Once a field shows a message, it is checked again on each change.</summary>
        public System.Func<HiggsField, string?>? FieldCheck { get; set; }

        /// <summary>Checks again every field that shows a message, so a message goes as soon as the value is fixed.</summary>
        public void RecheckErrors()
        {
            foreach (var field in EditableFields.Where(f => f.ErrorMessage != null))
                field.ErrorMessage = IsShown(field) ? FieldCheck?.Invoke(field) : null;
        }

        /// <summary>Removes every field message.</summary>
        public void ClearErrors()
        {
            foreach (var field in EditableFields) field.ErrorMessage = null;
        }

        /// <summary>True when the field shows now.</summary>
        public bool IsShown(HiggsField field) => FieldCondition?.Invoke(field) ?? true;

        /// <summary>The editable fields that show now: the ones checked and saved.</summary>
        public IEnumerable<HiggsField> ShownEditableFields => EditableFields.Where(IsShown);

        /// <summary>True when there is something to save and the user may change it.</summary>
        public bool CanSave => Action != HiggsActionType.View && ShownEditableFields.Any();

        // Each editable field's value when the page opened or was last saved.
        private Dictionary<HiggsField, string?> _baseline = new();

        /// <summary>Takes the current values as the saved state, e.g. once the page is built or after a save.</summary>
        public void MarkClean()
        {
            _baseline = EditableFields.ToDictionary(f => f, f => Normalize(f.Value));
            _seen = new Dictionary<HiggsField, string?>(_baseline);
        }

        // Each editable field's value when the page last looked, to tell which field the user just changed.
        private Dictionary<HiggsField, string?> _seen = new();

        /// <summary>
        /// Called with each editable field whose value changed since the page last looked (typed, picked or switched), so a
        /// product can react, e.g. load the saved record of the apartment just chosen. Null does nothing.
        /// </summary>
        public System.Func<HiggsField, System.Threading.Tasks.Task>? FieldChanged { get; set; }

        /// <summary>
        /// Finds the fields changed since the last call and hands each to <see cref="FieldChanged"/>. What the handler itself
        /// sets does not count as a change, so a handler cannot set itself off again.
        /// </summary>
        public async System.Threading.Tasks.Task RaiseFieldChangesAsync()
        {
            if (FieldChanged == null) return;
            var changed = EditableFields.Where(f => !_seen.TryGetValue(f, out var was) || was != Normalize(f.Value)).ToList();
            if (changed.Count == 0) return;
            _seen = EditableFields.ToDictionary(f => f, f => Normalize(f.Value));
            foreach (var field in changed) await FieldChanged(field);
            _seen = EditableFields.ToDictionary(f => f, f => Normalize(f.Value));
        }

        /// <summary>The editable fields whose value differs from the saved state.</summary>
        public IEnumerable<HiggsField> ChangedFields
            => EditableFields.Where(f => !_baseline.TryGetValue(f, out var was) || was != Normalize(f.Value));

        /// <summary>True when something was typed or picked that isn't saved yet.</summary>
        public bool IsDirty => ChangedFields.Any();

        // Empty and missing are the same, so focusing and leaving a box doesn't count as a change.
        private static string? Normalize(string? value) => string.IsNullOrEmpty(value) ? null : value;
    }
}
