using Higgs.Blazor.Models;
using System.Collections.Generic;
using System.Linq;

namespace DoWhatta.Web.Products.Studio.Models;

/// <summary>
/// Adapter for HierarchyProduct to implement IHierarchyNode.
/// </summary>
public class HierarchyProductNode : IHierarchyNode
{
    private readonly HierarchyProduct _product;

    public HierarchyProductNode(HierarchyProduct product)
    {
        _product = product;
    }

    public string Id => $"Product__{_product.Name}__{_product.Id}";
    public string Title => _product.Name;
    public string? Description => $"Product · {GetProductTypeName(_product.ProductType)}";
    public string? IconClass => "fe fe-package";
    
    public IEnumerable<IHierarchyNode>? Children => 
        _product.Features?.OrderBy(f => f.FeatureOrder).Select(f => new HierarchyFeatureNode(f));

    public HierarchyProduct Product => _product;

    private string GetProductTypeName(int type) => type switch
    {
        0 => "Mobile",
        1 => "Web",
        2 => "Hybrid",
        _ => "Unknown"
    };
}

/// <summary>
/// Adapter for HierarchyFeature to implement IHierarchyNode.
/// </summary>
public class HierarchyFeatureNode : IHierarchyNode
{
    public bool IsPending => _feature.IsPending;
    public bool ShowContextMenu => !_feature.IsPending;
    private readonly HierarchyFeature _feature;

    public HierarchyFeatureNode(HierarchyFeature feature)
    {
        _feature = feature;
    }

    public string Id => $"Feature__{_feature.FeatureName}__{_feature.Id}";
    public string Title => _feature.FeatureName;
    public string? Description => $"Feature · {(_feature.Pages?.Count ?? 0)} pages";
    public string? IconClass => "fe fe-settings";
    
    public IEnumerable<IHierarchyNode>? Children => 
        _feature.Pages?.OrderBy(p => p.DisplayOrder).Select(p => new HierarchyPageNode(p));

    public HierarchyFeature Feature => _feature;
}

/// <summary>
/// Adapter for HierarchyPage to implement IHierarchyNode.
/// </summary>
public class HierarchyPageNode : IHierarchyNode
{
    public bool IsPending => _page.IsPending;
    public bool ShowContextMenu => !_page.IsPending;
    private readonly HierarchyPage _page;

    public HierarchyPageNode(HierarchyPage page)
    {
        _page = page;
    }

    public string Id => $"Page__{_page.PageTitle}__{_page.Id}";
    public string Title => _page.PageTitle;
    public string? Description => $"Page · {(_page.Sections?.Count ?? 0)} sections";
    public string? IconClass => "fe fe-file-text";
    
    public IEnumerable<IHierarchyNode>? Children => 
        _page.Sections?.OrderBy(s => s.DisplayOrder).Select(s => new HierarchySectionNode(s));

    public HierarchyPage Page => _page;
}

/// <summary>
/// Adapter for HierarchySection to implement IHierarchyNode.
/// </summary>
public class HierarchySectionNode : IHierarchyNode
{
    public bool IsPending => _section.IsPending;
    public bool ShowContextMenu => !_section.IsPending;
    private readonly HierarchySection _section;

    public HierarchySectionNode(HierarchySection section)
    {
        _section = section;
    }

    public string Id => $"Section__{_section.PageTitle}__{_section.Id}";
    public string Title => _section.PageTitle;
    public string? Description => $"Section · {(_section.Fields?.Count ?? 0)} fields";
    public string? IconClass => "fe fe-layers";
    
    public IEnumerable<IHierarchyNode>? Children => 
        _section.Fields?.OrderBy(f => f.DisplayOrder).Select(f => new HierarchyFieldNode(f));

    public HierarchySection Section => _section;
}

/// <summary>
/// Adapter for HierarchyField to implement IHierarchyNode.
/// </summary>
public class HierarchyFieldNode : IHierarchyNode
{
    public bool IsPending => _field.IsPending;
    public bool ShowContextMenu => !_field.IsPending;
    private readonly HierarchyField _field;

    public HierarchyFieldNode(HierarchyField field)
    {
        _field = field;
    }

    public string Id => $"Field__{_field.FieldName}__{_field.Id}";
    public string Title => _field.FieldName;
    public string? Description => _field.FieldType;
    public string? IconClass => "fe fe-type";
    public IEnumerable<IHierarchyNode>? Children => null;

    public HierarchyField Field => _field;
}

// Original data models (kept for compatibility)
public class HierarchyProduct
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int ProductType { get; set; }
    public List<HierarchyFeature>? Features { get; set; }
    public string? WorkflowConfigJson { get; set; }
}

public class HierarchyFeature
{
    /// <summary>Proposed but not saved (Design by AI). Never set for rows loaded from the API.</summary>
    public bool IsPending { get; set; }
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string ProductId { get; set; } = string.Empty;
    public string FeatureName { get; set; } = string.Empty;
    public string FeatureCode { get; set; } = string.Empty;
    public int FeatureOrder { get; set; }
    public List<HierarchyPage>? Pages { get; set; }
    public string? WorkflowConfigJson { get; set; }
}

public class HierarchyPage
{
    /// <summary>Proposed but not saved (Design by AI). Never set for rows loaded from the API.</summary>
    public bool IsPending { get; set; }
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string FeatureId { get; set; } = string.Empty;
    public string PageTitle { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public PageType PageType { get; set; } = PageType.SinglePage;
    public List<HierarchySection>? Sections { get; set; }
    public string? WorkflowConfigJson { get; set; }
}

public class HierarchySection
{
    /// <summary>Proposed but not saved (Design by AI). Never set for rows loaded from the API.</summary>
    public bool IsPending { get; set; }
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string PageId { get; set; } = string.Empty;
    public string PageTitle { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public List<HierarchyField>? Fields { get; set; }
    public string? WorkflowConfigJson { get; set; }
}

public class HierarchyField
{
    /// <summary>Proposed but not saved (Design by AI). Never set for rows loaded from the API.</summary>
    public bool IsPending { get; set; }
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string PageSectionId { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string FieldType { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
}

public enum NodeType
{
    Product,
    Feature,
    Page,
    Section,
    Field
}

public enum PageType
{
    Hero,
    SinglePage,
    Wizard,
    Tab,
    Form
}
