using DoWhatta.Platform.DTO.Features.PageField.Models;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.Extenstions
{
    public static class HiggsFieldMapperExtension
    {
        public static HiggsField ToHiggsField(this PageFieldResponse dto)
        {
            try
            {
                if (dto == null)
                    throw new ArgumentNullException(nameof(dto));

                var field = new HiggsField
                {
                    PageFieldId = dto.PageFieldId,
                    PageSectionId = dto.PageSectionId,
                    DisplayName = dto.Placeholder ?? string.Empty,
                    FieldName = dto.FieldName ?? string.Empty,
                    FieldType = (HiggsFieldType)(int)dto.FieldType,
                    Placeholder = dto.Placeholder ?? string.Empty,
                    EntityFieldName = dto.EntityFieldName ?? dto.FieldName ?? string.Empty,
                    Tooltip = dto.Tooltip ?? string.Empty,
                    Value = dto.Value ?? string.Empty,
                    DisplayOrder = dto.DisplayOrder ?? 0,
                    IsRequired = dto.IsRequired,
                    IsVisible = dto.IsVisible,
                    IsReadOnly = dto.IsReadOnly,
                    Row = dto.Row ?? 0,
                    Width = dto.Width ?? 12,
                    CssClass = dto.CssClass ?? string.Empty,
                    Style = dto.Style ?? string.Empty,
                    OptionsJson = dto.OptionsJson ?? "[]",
                    DataLookupJson = dto.OptionsJson ?? "[]",
                    ValidationRulesJson = dto.ValidationRulesJson ?? "{}",
                    RenderConditionExpression = dto.RenderConditionExpression ?? string.Empty,
                    IsActive = dto.IsActive
                };

                if (!string.IsNullOrWhiteSpace(dto.OptionsJson))
                {
                    try
                    {
                        var options = JsonSerializer.Deserialize<Dictionary<string, string>>(dto.OptionsJson);
                        if (options != null && options.Any())
                            field.OptionsJson = dto.OptionsJson;
                    }
                    catch (JsonException)
                    {
                        //Console.WriteLine($"Invalid OptionsJson for field: {dto.FieldName}");
                    }
                }

                if (!string.IsNullOrWhiteSpace(dto.ValidationRulesJson))
                {
                    try
                    {
                        JsonDocument.Parse(dto.ValidationRulesJson);
                    }
                    catch (JsonException)
                    {
                        //Console.WriteLine($"Invalid ValidationRulesJson for field: {dto.FieldName}");
                    }
                }

                return field;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error mapping PageFieldResponse to HiggsField: {ex.Message}");
                return new HiggsField();
            }
        }

        public static List<HiggsField> ToHiggsFields(this IEnumerable<PageFieldResponse> dtos)
        {
            var list = new List<HiggsField>();

            try
            {
                if (dtos == null)
                    throw new ArgumentNullException(nameof(dtos));

                foreach (var dto in dtos)
                {
                    try
                    {
                        var field = dto.ToHiggsField();
                        if (field != null)
                            list.Add(field);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error mapping individual DTO: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error mapping DTO list: {ex.Message}");
            }

            return list;
        }
    }

}
