using HiggsBlazor.Builder;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Common
{
    public class HiggsControlData
    {
        public HeaderData Header { get; set; }
        public BannerData Banner { get; set; }
        public ContentData Content { get; set; }
    }


    public class HiggsField
    {
        public int PageFieldId { get; set; }
        public int PageSectionId { get; set; }
        public string DisplayName { get; set; }
        public string FieldName { get; set; } // Label for the field
        public HiggsFieldType FieldType { get; set; } // e.g. text, radio, dropdown, date
        public string? Placeholder { get; set; }
        public string EntityFieldName { get; set; }
        public string? Tooltip { get; set; }
        public string? Value { get; set; }
        public int? DisplayOrder { get; set; } = 0;
        public bool IsRequired { get; set; } = false;
        public bool IsVisible { get; set; } = true;
        public bool IsReadOnly { get; set; } = false;
        public int? Row { get; set; }
        public int? Width { get; set; }
        public string? CssClass { get; set; } // for styling (e.g., Bootstrap)
        public string? Style { get; set; } // inline style
        public string? DataLookupJson { get; set; }
        public Dictionary<string, object>? Parameters { get; set; } = new();
        public string? OptionsJson { get; set; }
        public string? ValidationRulesJson { get; set; }
        public string? RenderConditionExpression { get; set; }
        public bool IsActive { get; set; }

        /// <summary>What's wrong with the value, shown under the field; null when it's fine or not checked yet.</summary>
        public string? ErrorMessage { get; set; }

        /// <summary>The value came from the page address (a default such as "{{Query.id}}"), not from the user or a saved record: a
        /// drop-down drops it when it isn't one of its choices.</summary>
        public bool ValueFromAddress { get; set; }

        // Event callbacks for reactive binding
        public EventCallback<string?> ValueChanged { get; set; }
        public EventCallback<HiggsField> FieldChanged { get; set; }
    }


    public class DataLookupDefinition
    {
        public string? ServiceType { get; set; }
        public string? MethodName { get; set; }
        public string? DisplayField { get; set; } = "Name";
        public string? ValueField { get; set; } = "Id";
        public string? KeyField { get; set; } = "Code";
        public Dictionary<string, object>? Parameters { get; set; }
        public string Mode { get; set; } = "Internal";
        public string? Url { get; set; }
        public Dictionary<string, string>? Headers { get; set; }
    }



    public class HiggsDataTemplate
    {
        public string? Key { get; set; }
        public string? Value { get; set; }
        public string? Name { get; set; }

        public HiggsDataTemplate() { }

        public HiggsDataTemplate(string? key, string? value, string? name)
        {
            Key = key;
            Value = value;
            Name = name;
        }
    }

    #region Generic unified data model for page + controls

    public class PageLayoutData
    {
        public HeaderData Header { get; set; } = new();
        public BannerData Banner { get; set; } = new();
        public ContentData Content { get; set; } = new();
        public HiggsControlType ControlType { get; set; } = HiggsControlType.HiggsListView;
        public bool HasBanner { get; set; }
    }

    public class EntitySection<T>
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public IEnumerable<T>? Data { get; set; }
        public string DisplayField { get; set; } = string.Empty;
        public string GetDisplayValue(T item) => item.GetValue(DisplayField);
        public string GetDisplayValue(T item, string fieldName) => item.GetValue(fieldName);
    }

    public class HiggsPageControlData<TParent, TChild, TSelected>
    {
        public PageLayoutData Layout { get; set; } = new();
        public EntitySection<TParent> Parent { get; set; } = new();
        public EntitySection<TChild> Child { get; set; } = new();
        public TSelected? Selected { get; set; }
        public HiggsFormConfig<TParent> FormConfig { get; set; } = new();
        public Dictionary<string, object> Metadata { get; set; } = new();
        public string GetSelectedValue(string propertyName) => Selected.GetValue(propertyName);
    }


    public class HeaderData
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool Show { get; set; } = true;
    }


    public class HiggsTabData
    {
        public string Title { get; set; } = string.Empty;
        public RenderFragment? Content { get; set; }
    }

    public class HiggsTabItemData
    {
        public string Title { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public int ActiveTabIndex { get; set; } = 0;
    }

    public class ContentData
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class BannerData
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Image { get; set; } = string.Empty;
        public string TagLine { get; set; } = string.Empty;
        public string ActionName { get; set; } = string.Empty;
        public bool IsVisble { get; set; } = true;
        public bool IsShowTagLine { get; set; } = true;
        public HiggsBannerType Type { get; set; } = HiggsBannerType.Banner;
        public EventCallback<string> OnBannerActionClick { get; set; }
    }

    #endregion

}
