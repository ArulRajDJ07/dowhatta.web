using DoWhatta.Platform.DTO.Features.PageField.Models;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.Mapper
{
    public static class HiggsFieldMapper
    {
        public static HiggsField ToHiggsField(PageFieldResponse dto)
        {
            if (dto == null)
                throw new ArgumentNullException(nameof(dto));

            return new HiggsField
            {
                PageFieldId = dto.PageFieldId,
                PageSectionId = dto.PageSectionId,
                FieldName = dto.FieldName,
                FieldType =(HiggsFieldType) dto.FieldType,
                Placeholder = dto.Placeholder,
                EntityFieldName = dto.EntityFieldName,
                Tooltip = dto.Tooltip,
                Value = dto.Value,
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

        public static List<HiggsField> ToHiggsFields(List<PageFieldResponse> dtos)
        {
            if (dtos == null)
                throw new ArgumentNullException(nameof(dtos));

            return dtos.Select(ToHiggsField).ToList();
        }
    }

}
