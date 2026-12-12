using System.Collections.Generic;

namespace DoWhatta.Web.Products.KonnetIN.Core.Runtime
{
    // Shapes returned by the Product API runtime endpoints:
    //   GET api/product/runtime/context?organizationId&productId&platform
    //   GET api/product/runtime/snapshot/active?organizationId&productId

    public class RuntimeContext
    {
        public RuntimeUserContext UserContext { get; set; } = new();
        public RuntimePermissionModel PermissionModel { get; set; } = new();
        public RuntimeNavigationModel NavigationModel { get; set; } = new();
        public RuntimeApplicationState ApplicationState { get; set; } = new();
        public string? SnapshotId { get; set; }
        public string? SnapshotVersion { get; set; }
    }

    public class RuntimeUserContext
    {
        public string? UserId { get; set; }
        public string? DisplayName { get; set; }
        public List<string> RoleKeys { get; set; } = new();
    }

    public class RuntimePermissionModel
    {
        public List<string> Permissions { get; set; } = new();
    }

    public class RuntimeNavigationModel
    {
        public List<RuntimeNavItem> Items { get; set; } = new();
    }

    public class RuntimeNavItem
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string? Type { get; set; }
        public string? Platform { get; set; }
        public string? Name { get; set; }
        public string? Icon { get; set; }
        public string? Route { get; set; }
        public string? FeatureKey { get; set; }
        public string? PageKey { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsVisible { get; set; } = true;
    }

    public class RuntimeApplicationState
    {
        public string? LandingRoute { get; set; }
    }

    public class RuntimeSnapshot
    {
        public string? SnapshotId { get; set; }
        public string? Version { get; set; }
        public string? ProductName { get; set; }
        public string? LandingRoute { get; set; }
        public List<RuntimeFeature> Features { get; set; } = new();
    }

    public class RuntimeFeature
    {
        public string? Key { get; set; }
        public string? Name { get; set; }
        public bool IsEnabled { get; set; }
        public List<string> AllowedRoles { get; set; } = new();
        public List<RuntimePage> Pages { get; set; } = new();
    }

    public class RuntimePage
    {
        public int PageId { get; set; }
        public string? Key { get; set; }
        public string? Name { get; set; }
        public string? Route { get; set; }
        public List<string> AllowedRoles { get; set; } = new();
        public List<RuntimeSection> Sections { get; set; } = new();
    }

    public class RuntimeSection
    {
        public int SectionId { get; set; }
        public string? Name { get; set; }
        public string? EntityName { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsVisible { get; set; } = true;
        public string? LayoutTemplate { get; set; }
        /// <summary>e.g. {"events":{"OnLoad":[{"action":"callApi","url":"/api/...","httpMethod":"GET","resultPath":"x","bindAs":"object|list"}]}}</summary>
        public string? WorkflowJson { get; set; }
        public List<RuntimeField> Fields { get; set; } = new();
    }

    public class RuntimeField
    {
        public int FieldId { get; set; }
        public string? Name { get; set; }
        public string? EntityFieldName { get; set; }
        public string? FieldType { get; set; }
        public string? Placeholder { get; set; }
        public string? Tooltip { get; set; }
        public string? Value { get; set; }
        public int DisplayOrder { get; set; }
        public int Row { get; set; }
        public int Width { get; set; } = 12;
        public bool IsRequired { get; set; }
        public bool IsVisible { get; set; } = true;
        public bool IsReadOnly { get; set; }
        public bool IsActive { get; set; } = true;
        public string? CssClass { get; set; }
        public string? OptionsJson { get; set; }
    }

    /// <summary>A page resolved from the snapshot together with the feature it belongs to.</summary>
    public record RuntimePageMatch(RuntimeFeature Feature, RuntimePage Page);
}
