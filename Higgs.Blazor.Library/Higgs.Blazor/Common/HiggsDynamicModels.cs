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
    }

    /// <summary>One place in a section's grid: an editable field or a read-only value.</summary>
    public class HiggsDynamicCell
    {
        public int Row { get; set; }
        /// <summary>Grid width, 1-12.</summary>
        public int Width { get; set; } = 12;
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
    }

    public class HiggsDynamicPageModel
    {
        public string Title { get; set; } = string.Empty;
        public string? Subtitle { get; set; }
        public List<HiggsDynamicSection> Sections { get; set; } = new();

        /// <summary>The editable fields on the page, in order.</summary>
        public IEnumerable<HiggsField> EditableFields
            => Sections.SelectMany(s => s.Cells).Select(c => c.Field).OfType<HiggsField>().Where(f => !f.IsReadOnly);

        /// <summary>True when there is something to save.</summary>
        public bool CanSave => EditableFields.Any();
    }
}
