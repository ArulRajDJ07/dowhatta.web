using System.Globalization;
using System.Text.Json;
using Higgs.Blazor.Common;
using Higgs.Blazor.Components.Platform.Mobile;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Map pins for a list section that has a Map field: one per row with a usable position. The position is the
    /// field's own value ({"latitude","longitude"} / {"lat","lng"} or "12.97,77.59"), else the row's
    /// latitude/longitude (lat/lng). The pin's title is the row's other values, else its title or name.
    /// </summary>
    public static class RuntimeMapPins
    {
        public static List<HiggsMapMarker> For(JsonElement rows, HiggsField map, IReadOnlyList<HiggsField> others)
        {
            var pins = new List<HiggsMapMarker>();
            // One record (e.g. a partner's position, bound as a list) is one pin; anything else but a list of rows is none.
            if (rows.ValueKind == JsonValueKind.Object) rows = JsonDocument.Parse("[" + rows.GetRawText() + "]").RootElement;
            if (rows.ValueKind != JsonValueKind.Array) return pins;
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Object) continue;
                var at = Position(RuntimePageBuilder.Lookup(row, map.EntityFieldName)) ?? Position(row);
                if (at is not var (lat, lng)) continue;
                var parts = others.Select(f => RuntimeDisplayFormat.Format(f, RuntimePageBuilder.Lookup(row, f.EntityFieldName)))
                                  .Where(t => !string.IsNullOrWhiteSpace(t) && t != RuntimeDisplayFormat.Empty).ToList();
                var title = parts.FirstOrDefault() ?? Text(row, "title") ?? Text(row, "name") ?? "";
                var subtitle = parts.Count > 1 ? string.Join(" · ", parts.Skip(1)) : Text(row, "status") ?? "";
                pins.Add(new HiggsMapMarker { Latitude = lat, Longitude = lng, Title = title, Subtitle = subtitle });
            }
            return pins;
        }

        /// <summary>A latitude/longitude from an object or "lat,lng" text; null when there isn't a valid one (0,0 counts as none).</summary>
        public static (double Lat, double Lng)? Position(JsonElement? value)
        {
            double? lat = null, lng = null;
            switch (value)
            {
                case { ValueKind: JsonValueKind.Object } o:
                    lat = Number(o, "latitude") ?? Number(o, "lat");
                    lng = Number(o, "longitude") ?? Number(o, "lng") ?? Number(o, "lon");
                    break;
                case { ValueKind: JsonValueKind.String } s:
                    var bits = s.GetString()!.Split(',', StringSplitOptions.TrimEntries);
                    if (bits.Length == 2
                        && double.TryParse(bits[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var a)
                        && double.TryParse(bits[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var b))
                        (lat, lng) = (a, b);
                    break;
            }
            if (lat is not { } y || lng is not { } x) return null;
            if (y is < -90 or > 90 || x is < -180 or > 180 || (y == 0 && x == 0)) return null;
            return (y, x);
        }

        private static double? Number(JsonElement o, string name) => RuntimePageBuilder.Lookup(o, name) switch
        {
            { ValueKind: JsonValueKind.Number } n => n.GetDouble(),
            { ValueKind: JsonValueKind.String } s when double.TryParse(s.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) => d,
            _ => null,
        };

        private static string? Text(JsonElement o, string name)
            => RuntimePageBuilder.Lookup(o, name) is { ValueKind: JsonValueKind.String } s && !string.IsNullOrWhiteSpace(s.GetString()) ? s.GetString() : null;
    }
}
