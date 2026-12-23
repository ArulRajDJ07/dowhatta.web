using System.Globalization;
using Higgs.Blazor;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// A form's values, typed, keyed by each field's entityFieldName (its name when it has none). Invalid lists the
    /// fields whose text isn't a valid value of their type; they are left out of Values.
    /// </summary>
    public sealed record RuntimeFormValues(IReadOnlyDictionary<string, object?> Values, IReadOnlyList<string> Invalid)
    {
        /// <summary>
        /// Reads the editable fields of a page: numbers as decimal, dates as DateOnly, date-times as DateTime,
        /// times as TimeOnly, switches as bool, multi-choice fields as string[], everything else as string.
        /// Empty fields are null.
        /// </summary>
        /// <param name="shownOnly">Only the fields that show now (the default, for saving); false reads hidden ones too.</param>
        public static RuntimeFormValues Read(HiggsDynamicPageModel model, bool shownOnly = true)
        {
            var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            var invalid = new List<string>();
            foreach (var field in shownOnly ? model.ShownEditableFields : model.EditableFields)
            {
                var key = string.IsNullOrWhiteSpace(field.EntityFieldName) ? field.FieldName : field.EntityFieldName;
                if (string.IsNullOrWhiteSpace(key)) continue;
                if (TryConvert(field.FieldType, field.Value, out var value)) values[key] = value;
                else invalid.Add(field.DisplayName);
            }
            return new RuntimeFormValues(values, invalid);
        }

        public static bool TryConvert(HiggsFieldType type, string? text, out object? value)
        {
            value = null;
            var inv = CultureInfo.InvariantCulture;
            if (type is HiggsFieldType.ToggleSwitch or HiggsFieldType.Boolean)
            {
                value = text is not null && (text == "1" || text.Equals("true", StringComparison.OrdinalIgnoreCase));
                return true;
            }
            if (string.IsNullOrWhiteSpace(text)) return true;

            switch (type)
            {
                case HiggsFieldType.Number or HiggsFieldType.Currency or HiggsFieldType.Percentage
                    or HiggsFieldType.Slider or HiggsFieldType.Range or HiggsFieldType.Stepper or HiggsFieldType.Rating:
                    if (!decimal.TryParse(text, NumberStyles.Number, inv, out var number)) return false;
                    value = number; return true;
                case HiggsFieldType.Date:
                    if (!DateOnly.TryParse(text, inv, DateTimeStyles.None, out var date)) return false;
                    value = date; return true;
                case HiggsFieldType.DateTime:
                    if (!DateTime.TryParse(text, inv, DateTimeStyles.None, out var dateTime)) return false;
                    value = dateTime; return true;
                case HiggsFieldType.Time:
                    if (!TimeOnly.TryParse(text, inv, DateTimeStyles.None, out var time)) return false;
                    value = time; return true;
                case HiggsFieldType.MultiSelect or HiggsFieldType.CheckBoxMultiSelect:
                    value = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    return true;
                default:
                    value = text; return true;
            }
        }
    }
}
