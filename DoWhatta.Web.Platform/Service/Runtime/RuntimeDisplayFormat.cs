using System.Globalization;
using System.Text.Json;
using Higgs.Blazor;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// How a loaded value reads on a page, for every product: rupees in Indian grouping, dates and times in the
    /// display time zone (the API sends UTC), the option's label instead of its stored value, and a dash when empty.
    /// </summary>
    public static class RuntimeDisplayFormat
    {
        public const string Empty = "—";

        private static readonly CultureInfo India = CultureInfo.GetCultureInfo("en-IN");
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly JsonSerializerOptions OptionJson = new() { PropertyNameCaseInsensitive = true };

        /// <summary>Where dates and times are shown (DoWhattaRuntime:DisplayTimeZone; India Standard Time by default).</summary>
        public static TimeZoneInfo Zone { get; set; } = FindZone("Asia/Kolkata") ?? TimeZoneInfo.Local;

        public static TimeZoneInfo? FindZone(string? id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException) { return null; }
        }

        /// <summary>The text for a field's loaded value; the dash when it is missing or empty.</summary>
        public static string Format(HiggsField field, JsonElement? value)
        {
            if (value is not { } e || e.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return Empty;
            if (Labels(field) is { Count: > 0 } labels)
            {
                var chosen = Values(e).Select(v => labels.TryGetValue(v, out var label) ? label : v).ToList();
                return chosen.Count == 0 ? Empty : string.Join(", ", chosen);
            }

            var text = e.ValueKind == JsonValueKind.String ? e.GetString() : e.ValueKind == JsonValueKind.Array ? string.Join(", ", Values(e)) : e.ToString();
            if (string.IsNullOrWhiteSpace(text)) return Empty;
            decimal number = 0;
            var isNumber = e.ValueKind == JsonValueKind.Number ? e.TryGetDecimal(out number)
                : decimal.TryParse(text, NumberStyles.Number, Inv, out number);

            return field.FieldType switch
            {
                HiggsFieldType.Currency when isNumber => "₹" + number.ToString(number == decimal.Truncate(number) ? "#,##0" : "#,##0.00", India),
                HiggsFieldType.Number or HiggsFieldType.Stepper or HiggsFieldType.Slider or HiggsFieldType.Range when isNumber
                    => number.ToString("#,##0.##", India),
                HiggsFieldType.Percentage when isNumber => number.ToString("0.##", Inv) + "%",
                HiggsFieldType.ToggleSwitch => IsTrue(e, text) ? "On" : "Off",
                HiggsFieldType.Boolean => IsTrue(e, text) ? "Yes" : "No",
                HiggsFieldType.Date => Date(text) ?? text,
                HiggsFieldType.DateTime => DateTime(text) ?? text,
                HiggsFieldType.Time when TimeOnly.TryParse(text, Inv, DateTimeStyles.None, out var t) => t.ToString("h:mm tt", Inv),
                _ => text,
            };
        }

        // A calendar date: one with a time zone (…Z, +05:30) is the date in the display zone; a bare date stays as it is.
        private static string? Date(string text)
        {
            if (!System.DateTime.TryParse(text, Inv, DateTimeStyles.RoundtripKind, out var d)) return null;
            if (d.Kind != DateTimeKind.Unspecified) d = TimeZoneInfo.ConvertTime(DateTimeOffset.Parse(text, Inv), Zone).DateTime;
            return d.ToString("dd MMM yyyy", Inv);
        }

        // A moment: the API sends UTC, so one without a zone is read as UTC; shown in the display zone.
        private static string? DateTime(string text)
        {
            if (!System.DateTime.TryParse(text, Inv, DateTimeStyles.RoundtripKind, out var d)) return null;
            var utc = d.Kind switch
            {
                DateTimeKind.Unspecified => new DateTimeOffset(d, TimeSpan.Zero),
                _ => DateTimeOffset.Parse(text, Inv),
            };
            return TimeZoneInfo.ConvertTime(utc, Zone).ToString("dd MMM yyyy, h:mm tt", Inv);
        }

        private static bool IsTrue(JsonElement e, string text)
            => e.ValueKind == JsonValueKind.True || text == "1" || text.Equals("true", StringComparison.OrdinalIgnoreCase);

        // Stored values: an array's items, or a comma-separated string's parts.
        private static IEnumerable<string> Values(JsonElement e) => e.ValueKind switch
        {
            JsonValueKind.Array => e.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : v.ToString()).Where(v => v.Length > 0),
            JsonValueKind.String => (e.GetString() ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            _ => new[] { e.ToString() },
        };

        // Fixed choices of the field (OptionsJson: [{"Text","Value"}]), by value. Choices loaded from the API aren't known here.
        private static Dictionary<string, string>? Labels(HiggsField field)
        {
            if (string.IsNullOrWhiteSpace(field.OptionsJson)) return null;
            try
            {
                return JsonSerializer.Deserialize<List<HiggsDropDownItem>>(field.OptionsJson, OptionJson)?
                    .Where(o => o.Value != null)
                    .GroupBy(o => o.Value!, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First().Text ?? g.Key, StringComparer.OrdinalIgnoreCase);
            }
            catch (JsonException) { return null; }
        }
    }
}
