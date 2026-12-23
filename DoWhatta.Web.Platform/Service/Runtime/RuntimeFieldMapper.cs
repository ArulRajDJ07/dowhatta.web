using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;
using Higgs.Blazor;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// The bridge from a published snapshot field (FieldDto) to the Higgs control model (HiggsField), for every product.
    /// Beside the Studio builder's mapper for PageFieldResponse (HiggsFieldMapperExtension), which reads live metadata.
    /// - Field type: the snapshot sends the PageFieldType name; HiggsFieldType has the same names and numbers.
    /// - Fixed choices (FieldDto.Options, else a list in OptionsJson) become OptionsJson as [{"Text","Value"}],
    ///   the shape HiggsDropDown and HiggsQuestion read.
    /// - Choices loaded from the Product API (FieldDto.OptionsSource) become DataLookupJson with
    ///   Mode <see cref="ProductApiLookupMode"/>, served by ProductApiLookupHandler.
    /// </summary>
    public static class RuntimeFieldMapper
    {
        /// <summary>DataLookupDefinition.Mode for choices loaded from a Product API endpoint.</summary>
        public const string ProductApiLookupMode = "ProductApi";

        /// <summary>Width used when the snapshot gives none: the whole row (12 columns).</summary>
        public const int FullWidth = 12;

        // Names the metadata has used for types whose Higgs name differs.
        private static readonly Dictionary<string, HiggsFieldType> Aliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Text"] = HiggsFieldType.TextBox, ["Textbox"] = HiggsFieldType.TextBox,
            ["Select"] = HiggsFieldType.DropDown, ["Radio"] = HiggsFieldType.RadioButton,
            ["CheckBox"] = HiggsFieldType.CheckBoxSingleSelect, ["Checkbox"] = HiggsFieldType.CheckBoxSingleSelect,
            ["Phone"] = HiggsFieldType.Telephone, ["Toggle"] = HiggsFieldType.ToggleSwitch, ["Switch"] = HiggsFieldType.ToggleSwitch,
        };

        private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = null };

        /// <summary>The Higgs type for a snapshot field type name (or number); false when it isn't one.</summary>
        public static bool TryFieldType(string? name, out HiggsFieldType type)
        {
            type = HiggsFieldType.TextBox;
            var n = name?.Trim();
            if (string.IsNullOrEmpty(n)) return false;
            if (Aliases.TryGetValue(n, out type)) return true;
            if (int.TryParse(n, out var number))
            {
                type = (HiggsFieldType)number;
                return Enum.IsDefined(type);
            }
            return Enum.TryParse(n, true, out type) && Enum.IsDefined(type);
        }

        /// <summary>The Higgs type for a snapshot field; a text box when the name is unknown.</summary>
        public static HiggsFieldType FieldType(string? name) => TryFieldType(name, out var t) ? t : HiggsFieldType.TextBox;

        /// <summary>Where <see cref="ToHiggsField"/> keeps the field's optionsJson as written (HiggsField.Parameters).</summary>
        public const string MetadataOptionsKey = "metadataOptionsJson";

        /// <summary>One snapshot field as a Higgs control model, inside section <paramref name="sectionId"/>.</summary>
        public static HiggsField ToHiggsField(this FieldDto field, long sectionId)
        {
            var name = field.Name ?? "";
            return new HiggsField
            {
                PageFieldId = unchecked((int)field.FieldId),
                PageSectionId = unchecked((int)sectionId),
                DisplayName = name,
                FieldName = name,
                FieldType = FieldType(field.FieldType),
                Placeholder = field.Placeholder,
                EntityFieldName = !string.IsNullOrWhiteSpace(field.EntityFieldName) ? field.EntityFieldName! : name,
                Tooltip = field.Tooltip,
                Value = field.Value,
                DisplayOrder = field.DisplayOrder,
                Row = field.Row,
                Width = field.Width is > 0 and <= FullWidth ? field.Width : FullWidth,
                IsRequired = field.IsRequired,
                IsVisible = field.IsVisible,
                IsReadOnly = field.IsReadOnly,
                IsActive = field.IsActive,
                CssClass = field.CssClass,
                Style = field.Style,
                OptionsJson = OptionsJsonFor(field),
                DataLookupJson = LookupJsonFor(field.OptionsSource),
                ValidationRulesJson = field.ValidationRulesJson,
                RenderConditionExpression = field.RenderConditionExpression,
                // The options as the metadata wrote them, with keys the Higgs controls don't read (a choice card's icon
                // and description, a document card's icon), for full-screen flow steps (RuntimeScreen).
                Parameters = string.IsNullOrWhiteSpace(field.OptionsJson) ? new() : new() { [MetadataOptionsKey] = field.OptionsJson },
            };
        }

        /// <summary>A section's fields as Higgs control models, in row then display order.</summary>
        public static List<HiggsField> ToHiggsFields(this IEnumerable<FieldDto> fields, long sectionId)
            => fields.OrderBy(f => f.Row ?? int.MaxValue).ThenBy(f => f.DisplayOrder).ThenBy(f => f.FieldId)
                     .Select(f => f.ToHiggsField(sectionId)).ToList();

        /// <summary>The field's fixed choices as Higgs reads them ([{"Text","Value"}]), or null when it has none.</summary>
        public static string? OptionsJsonFor(FieldDto field)
        {
            var options = field.Options?.Select(o => new HiggsDropDownItem { Value = o.Value, Text = o.Text }).ToList()
                          ?? ParseOptionList(field.OptionsJson);
            return options is { Count: > 0 }
                ? JsonSerializer.Serialize(options.Select(o => new { o.Text, o.Value }), Json)
                : null;
        }

        /// <summary>The DataLookupJson for choices loaded from the Product API, or null for fixed choices.</summary>
        public static string? LookupJsonFor(FieldOptionsSourceDto? source)
        {
            if (source == null || string.IsNullOrWhiteSpace(source.Url)) return null;
            var lookup = new DataLookupDefinition
            {
                Mode = ProductApiLookupMode,
                Url = source.Url,
                ValueField = string.IsNullOrWhiteSpace(source.ValueField) ? "value" : source.ValueField,
                DisplayField = string.IsNullOrWhiteSpace(source.TextField) ? "text" : source.TextField,
                KeyField = string.IsNullOrWhiteSpace(source.ValueField) ? "value" : source.ValueField,
                MethodName = source.Lookup,
            };
            return JsonSerializer.Serialize(lookup, Json);
        }

        // For snapshots from an API that doesn't fill Options yet: ["A","B"] or [{"value":..,"text"|"name"|"label":..}].
        private static List<HiggsDropDownItem>? ParseOptionList(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
                var list = new List<HiggsDropDownItem>();
                foreach (var o in doc.RootElement.EnumerateArray())
                {
                    if (o.ValueKind == JsonValueKind.String)
                    {
                        var s = o.GetString() ?? "";
                        list.Add(new HiggsDropDownItem { Value = s, Text = s });
                    }
                    else if (o.ValueKind == JsonValueKind.Object)
                    {
                        var value = Prop(o, "value", "id", "key");
                        var text = Prop(o, "text", "name", "label") ?? value;
                        if (value != null) list.Add(new HiggsDropDownItem { Value = value, Text = text });
                    }
                }
                return list;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string? Prop(JsonElement o, params string[] names)
        {
            foreach (var p in o.EnumerateObject())
                if (names.Any(n => string.Equals(n, p.Name, StringComparison.OrdinalIgnoreCase)))
                    return p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.ToString();
            return null;
        }
    }
}
