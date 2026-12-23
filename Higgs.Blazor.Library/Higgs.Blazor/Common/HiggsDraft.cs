using System;
using System.Collections.Generic;
using System.Linq;

namespace Higgs.Blazor.Common
{
    /// <summary>
    /// What the user has typed on a metadata page but not saved, kept in the browser tab so it survives a dropped
    /// connection. If the server connection is lost for good and the page reloads, the values come back.
    /// Passwords and identity numbers are never kept.
    /// </summary>
    public static class HiggsDraft
    {
        /// <summary>Storage key prefix in the tab's sessionStorage.</summary>
        public const string KeyPrefix = "higgs-draft:";

        private static readonly HashSet<HiggsFieldType> NeverKept = new() { HiggsFieldType.Password, HiggsFieldType.SSN };

        /// <summary>A field's name in a draft: its entity field name, or its page field id.</summary>
        public static string KeyOf(HiggsField field)
            => string.IsNullOrWhiteSpace(field.EntityFieldName) ? $"#{field.PageFieldId}" : field.EntityFieldName;

        /// <summary>The unsaved values on the page, by field; empty when nothing is unsaved.</summary>
        public static Dictionary<string, string?> Capture(HiggsDynamicPageModel model)
        {
            var draft = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var field in model.ChangedFields.Where(f => !NeverKept.Contains(f.FieldType)))
                draft[KeyOf(field)] = field.Value;
            return draft;
        }

        /// <summary>Puts kept values back into the page's fields; returns how many fields it filled.</summary>
        public static int Apply(HiggsDynamicPageModel model, IReadOnlyDictionary<string, string?>? draft)
        {
            if (draft == null || draft.Count == 0) return 0;
            var lookup = new Dictionary<string, string?>(draft, StringComparer.OrdinalIgnoreCase);
            var filled = 0;
            foreach (var field in model.EditableFields.Where(f => !NeverKept.Contains(f.FieldType)))
            {
                if (!lookup.TryGetValue(KeyOf(field), out var value) || field.Value == value) continue;
                field.Value = value;
                filled++;
            }
            return filled;
        }
    }
}
