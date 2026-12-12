using Higgs.Blazor;
using System;
using System.Collections.Generic;

namespace Higgs.Blazor.Common
{
    // Render models for metadata-driven pages and menus. They carry no product or API types, so any product
    // (Konnet, Studio, ...) maps its own metadata (for DoWhatta: the published runtime snapshot) into them and
    // renders with HiggsDynamicPage / HiggsDynamicNav.

    /// <summary>One link in a role-based menu.</summary>
    public class HiggsNavLink
    {
        public string Name { get; set; } = string.Empty;
        /// <summary>Font Awesome classes, e.g. "fas fa-home".</summary>
        public string Icon { get; set; } = "fas fa-circle";
        public string Href { get; set; } = "/";
        public bool IsActive { get; set; }
    }

    /// <summary>A titled group of menu links (a menu category). Title may be empty for loose links.</summary>
    public class HiggsNavGroup
    {
        public string? Title { get; set; }
        public string? Icon { get; set; }
        public List<HiggsNavLink> Links { get; set; } = new();
    }

    public enum HiggsDynamicSectionKind
    {
        /// <summary>Editable fields, rendered with HiggsFormBuilder.</summary>
        Form,
        /// <summary>Read-only values of one record (stats, labels, progress, buttons).</summary>
        Details,
        /// <summary>Read-only rows of a list of records.</summary>
        List
    }

    /// <summary>A display value of a read-only field (already formatted for showing).</summary>
    public class HiggsDisplayValue
    {
        public string Label { get; set; } = string.Empty;
        public string? Text { get; set; }
        public HiggsFieldType FieldType { get; set; } = HiggsFieldType.Label;
        /// <summary>Grid width 1-12.</summary>
        public int Width { get; set; } = 12;
        public int Row { get; set; }
        /// <summary>For Button/Link: where it goes.</summary>
        public string? Href { get; set; }
        /// <summary>For ProgressBar: 0-100.</summary>
        public double? Percent { get; set; }
        public bool IsNumber { get; set; }
    }

    public class HiggsDynamicSection
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public HiggsDynamicSectionKind Kind { get; set; } = HiggsDynamicSectionKind.Form;
        /// <summary>Form sections: the editable fields.</summary>
        public List<HiggsField> Fields { get; set; } = new();
        /// <summary>Details sections: the values of the record.</summary>
        public List<HiggsDisplayValue> Values { get; set; } = new();
        /// <summary>List sections: one list of values per record.</summary>
        public List<List<HiggsDisplayValue>> Rows { get; set; } = new();
        /// <summary>List sections: column names (shown when there are no rows).</summary>
        public List<string> Columns { get; set; } = new();
        /// <summary>Shown when a list has no rows, e.g. "No tasks yet".</summary>
        public string? EmptyText { get; set; }
    }

    public class HiggsDynamicPageModel
    {
        public string Title { get; set; } = string.Empty;
        public string? Subtitle { get; set; }
        public List<HiggsDynamicSection> Sections { get; set; } = new();
        public bool CanSave { get; set; }
        /// <summary>Set when the page can't be shown (not found, role not allowed, API unreachable).</summary>
        public string? Error { get; set; }
    }
}
