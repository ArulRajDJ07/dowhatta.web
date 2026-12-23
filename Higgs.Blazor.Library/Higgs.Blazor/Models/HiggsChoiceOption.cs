using Higgs.Blazor.Common;

namespace Higgs.Blazor.Models
{
    /// <summary>
    /// One card of a full-screen choice step (vehicle, city, role): the value kept, the text shown, and optionally a
    /// line under it, an icon class, and a box to type a value of one's own ("Other").
    /// </summary>
    public sealed class HiggsChoiceOption
    {
        public string Value { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string Description { get; set; }
        public string Icon { get; set; }
        /// <summary>Choosing it shows a box; what is typed there becomes the value.</summary>
        public bool FreeText { get; set; }
        public string Placeholder { get; set; }
    }

    /// <summary>One upload card of a full-screen documents step: the file field it fills, its icon and the file types it takes.</summary>
    public sealed class HiggsDocumentItem
    {
        public HiggsField Field { get; set; } = default!;
        public string Icon { get; set; }
        public string Accept { get; set; }
        /// <summary>The line under the title before a file is chosen; the field's tooltip when not given.</summary>
        public string Hint { get; set; }
    }
}
