using System.Collections.Generic;

namespace DoWhatta.Web.Products.Studio.Models;

public class FormFieldTemplate
{
    public string Type { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
}

public class FormSectionTemplate
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "fe-layers";
    public string LayoutStyle { get; set; } = "Single";
}

public class SectionTemplate
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "fe-layers";
    public int FieldCount { get; set; }
    public bool IsPopular { get; set; }
}

public class FormFieldDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string PageSectionId { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string FieldType { get; set; } = string.Empty;
    public string Placeholder { get; set; } = string.Empty;
    public string HelpText { get; set; } = string.Empty;
    public bool Required { get; set; }
    public bool ReadOnly { get; set; }
    public bool Enabled { get; set; } = true;
    public int DisplayOrder { get; set; }
    
    // Binding properties
    public string? BindToEntity { get; set; }
    public string? BindToProperty { get; set; }
    public string? BindingMode { get; set; } = "Two-Way";
    
    // Validation properties
    public int? MinLength { get; set; }
    public int? MaxLength { get; set; }
    public string? ValidationRegex { get; set; }
    public string? CustomValidationRule { get; set; }
    
    // Visibility properties
    public bool HasVisibilityRule { get; set; }
    public string? VisibilityCondition { get; set; }
}

public class FormSectionDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string PageId { get; set; } = string.Empty;
    public string SectionName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Icon { get; set; } = "fe-layers";
    public string LayoutStyle { get; set; } = "Single";
    public bool Enabled { get; set; } = true;
    public bool Collapsed { get; set; }
    public int DisplayOrder { get; set; }
    public List<FormFieldDefinition> Fields { get; set; } = new();
    
    // Visibility properties
    public bool HasVisibilityRule { get; set; }
    public string? VisibilityCondition { get; set; }
}

public class FormPageDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string FeatureId { get; set; } = string.Empty;
    public string PageTitle { get; set; } = string.Empty;
    public string LayoutType { get; set; } = "Single Page";
    public PageType PageType { get; set; } = PageType.SinglePage;
    public bool ShowSectionHeaders { get; set; } = true;
    public string InitialVisibility { get; set; } = "Visible";
    public List<FormSectionDefinition> Sections { get; set; } = new();
    
    // Data source binding
    public string? BindToEntity { get; set; }
    public string? BindingMode { get; set; } = "Two-Way";
    public string? RowIdentifier { get; set; } = "Id";
    
    // Helper properties
    public bool IsPageBuilder => PageType != PageType.Form;
    public bool IsFormBuilder => !IsPageBuilder;
}

public enum FormBuilderTab
{
    Structure,
    Form
}

public enum FormBuilderInspectorContext
{
    None,
    Page,
    Section,
    Field
}
