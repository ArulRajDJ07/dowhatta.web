using System.Collections.Generic;

namespace Higgs.Blazor.Models;

/// <summary>
/// Represents a node in a hierarchy structure.
/// Used by HiggsHierarchyBuilder for generic hierarchical visualizations.
/// </summary>
public interface IHierarchyNode
{
    /// <summary>
    /// Unique identifier for the node.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// Display title of the node.
    /// </summary>
    string Title { get; }

    /// <summary>
    /// Optional description or metadata.
    /// </summary>
    string? Description { get; }

    /// <summary>
    /// Child nodes in the hierarchy.
    /// </summary>
    IEnumerable<IHierarchyNode>? Children { get; }

    /// <summary>
    /// Optional icon class (e.g., Feather icon class).
    /// </summary>
    string? IconClass { get; }

    /// <summary>
    /// Flag to show or hide the node. Defaults to true if not specified.
    /// </summary>
    bool IsVisible => true;

    /// <summary>
    /// Flag to show or hide the context menu for this node. Defaults to true if not specified.
    /// </summary>
    bool ShowContextMenu => true;

    /// <summary>
    /// Flag to show children when the node is collapsed. Defaults to false if not specified.
    /// When true, child nodes remain visible even when the parent is collapsed.
    /// </summary>
    bool ShowChildrenWhenCollapsed => false;

    /// <summary>
    /// True for a node that is only proposed (for example by Design by AI) and not saved yet.
    /// The builder draws it with a dashed outline. Defaults to false.
    /// </summary>
    bool IsPending => false;
}
