namespace Higgs.Blazor.Enums;

/// <summary>
/// Layout modes for hierarchy visualization.
/// </summary>
public enum HierarchyLayout
{
    /// <summary>
    /// All nodes arranged vertically.
    /// </summary>
    Vertical,

    /// <summary>
    /// All nodes arranged horizontally.
    /// </summary>
    Horizontal,

    /// <summary>
    /// Automatically chooses vertical or horizontal based on child count.
    /// Uses horizontal for 3 or fewer children, vertical for more.
    /// </summary>
    Hybrid
}
