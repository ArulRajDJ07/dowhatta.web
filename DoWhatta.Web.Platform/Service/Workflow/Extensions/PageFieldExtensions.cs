using System.Collections.Generic;
using System.Linq;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using Higgs.Blazor;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.Service.Workflow.Extensions
{
    /// <summary>
    /// Extension methods for mapping PageFieldResponse to HiggsField.
    /// These extensions support the meta-driven rendering workflow.
    /// </summary>
    public static class PageFieldExtensions
    {
        /// <summary>
        /// Converts a single PageFieldResponse to HiggsField.
        /// </summary>
        public static HiggsField ToHiggsField(this PageFieldResponse dto)
        {
            return new HiggsField
            {
                PageFieldId = dto.PageFieldId,
                PageSectionId = dto.PageSectionId,
                FieldName = dto.FieldName ?? "UnknownField",
                EntityFieldName = dto.EntityFieldName ?? dto.FieldName ?? "UnknownField",
                FieldType = (HiggsFieldType)dto.FieldType,
                Placeholder = dto.Placeholder ?? string.Empty,
                Tooltip = dto.Tooltip ?? string.Empty,
                Value = dto.Value?.ToString() ?? string.Empty,
                DisplayOrder = dto.DisplayOrder,
                IsRequired = dto.IsRequired,
                IsVisible = dto.IsVisible,
                IsReadOnly = dto.IsReadOnly,
                Row = dto.Row,
                Width = dto.Width,
                CssClass = dto.CssClass,
                Style = dto.Style,
                OptionsJson = dto.OptionsJson,
                DataLookupJson = dto.OptionsJson,
                ValidationRulesJson = dto.ValidationRulesJson,
                RenderConditionExpression = dto.RenderConditionExpression,
                IsActive = dto.IsActive
            };
        }

        /// <summary>
        /// Converts a collection of PageFieldResponse to HiggsField list.
        /// </summary>
        public static List<HiggsField> ToHiggsFields(this IEnumerable<PageFieldResponse> dtos)
        {
            return dtos.Select(dto => dto.ToHiggsField()).ToList();
        }

        /// <summary>
        /// Maps an integer field type to HiggsFieldType enum.
        /// </summary>
        public static HiggsFieldType ToHiggsFieldType(this int fieldType)
        {
            return (HiggsFieldType)fieldType;
        }

        /// <summary>
        /// Maps a string field type to HiggsFieldType enum.
        /// </summary>
        public static HiggsFieldType ToHiggsFieldType(this string? fieldType)
        {
            return fieldType?.ToLower() switch
            {
                "text" or "textbox" => HiggsFieldType.TextBox,
                "email" => HiggsFieldType.Email,
                "password" => HiggsFieldType.Password,
                "number" => HiggsFieldType.Number,
                "date" => HiggsFieldType.Date,
                "datetime" => HiggsFieldType.DateTime,
                "boolean" or "checkbox" => HiggsFieldType.Boolean,
                "dropdown" or "select" => HiggsFieldType.DropDown,
                "textarea" => HiggsFieldType.TextArea,
                "multiselect" => HiggsFieldType.MultiSelect,
                "radio" or "radiobutton" => HiggsFieldType.RadioButton,
                "file" or "fileupload" => HiggsFieldType.FileUpload,
                _ => HiggsFieldType.TextBox
            };
        }

        /// <summary>
        /// Creates a HiggsField with default values.
        /// Useful for creating fallback fields when API is unavailable.
        /// </summary>
        public static HiggsField CreateDefaultField(
            string fieldName,
            string displayName,
            HiggsFieldType fieldType = HiggsFieldType.TextBox,
            int displayOrder = 0,
            bool isRequired = false,
            string? defaultValue = null)
        {
            return new HiggsField
            {
                FieldName = fieldName,
                EntityFieldName = fieldName,
                DisplayName = displayName,
                FieldType = fieldType,
                Placeholder = $"Enter {displayName.ToLower()}",
                Tooltip = $"Set the {displayName.ToLower()} for this item",
                Value = defaultValue ?? string.Empty,
                DisplayOrder = displayOrder,
                Parameters = new Dictionary<string, object>
                {
                    ["Required"] = isRequired,
                    ["ReadOnly"] = false,
                    ["ValidationRules"] = isRequired ? "required" : string.Empty,
                    ["MinLength"] = 0,
                    ["MaxLength"] = fieldType == HiggsFieldType.TextArea ? 500 : 100,
                    ["Pattern"] = string.Empty
                }
            };
        }
    }
}


