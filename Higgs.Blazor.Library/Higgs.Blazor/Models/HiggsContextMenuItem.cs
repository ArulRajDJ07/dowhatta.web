using System;
using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Models;

/// <summary>
/// Represents a single item in a context menu.
/// </summary>
public class HiggsContextMenuItem
{
    /// <summary>
    /// Gets or sets the unique identifier for this menu item.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Gets or sets the display label for the menu item.
    /// </summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the icon class (e.g., Feather icon class).
    /// </summary>
    public string? IconClass { get; set; }

    /// <summary>
    /// Gets or sets whether this item is a divider (separator).
    /// </summary>
    public bool IsDivider { get; set; }

    /// <summary>
    /// Gets or sets whether this item should be styled as a danger action (e.g., delete).
    /// </summary>
    public bool IsDanger { get; set; }

    /// <summary>
    /// Gets or sets whether this menu item is visible.
    /// </summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>
    /// Gets or sets whether this menu item is enabled.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets custom CSS classes for this menu item.
    /// </summary>
    public string? CssClass { get; set; }

    /// <summary>
    /// Gets or sets the action to execute when this menu item is clicked.
    /// </summary>
    public Action? Action { get; set; }

    /// <summary>
    /// Gets or sets custom data associated with this menu item.
    /// </summary>
    public object? Data { get; set; }

    /// <summary>
    /// Creates a new context menu item.
    /// </summary>
    public HiggsContextMenuItem()
    {
    }

    /// <summary>
    /// Creates a new context menu item with the specified label and action.
    /// </summary>
    public HiggsContextMenuItem(string label, Action action, string? iconClass = null)
    {
        Label = label;
        Action = action;
        IconClass = iconClass;
    }

    /// <summary>
    /// Creates a divider menu item.
    /// </summary>
    public static HiggsContextMenuItem Divider()
    {
        return new HiggsContextMenuItem { IsDivider = true };
    }

    /// <summary>
    /// Creates a danger menu item (typically used for delete actions).
    /// </summary>
    public static HiggsContextMenuItem CreateDanger(string label, Action action, string? iconClass = null)
    {
        return new HiggsContextMenuItem(label, action, iconClass)
        {
            IsDanger = true
        };
    }
}
