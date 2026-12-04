using System;
using System.Collections.Generic;

namespace Higgs.Blazor.Models;

/// <summary>
/// Fluent builder for creating context menu item collections.
/// </summary>
public class HiggsContextMenuBuilder
{
    private readonly List<HiggsContextMenuItem> _items = new();

    /// <summary>
    /// Adds a menu item with the specified label, icon, and action.
    /// </summary>
    public HiggsContextMenuBuilder AddItem(string label, Action action, string? iconClass = null, bool isVisible = true)
    {
        _items.Add(new HiggsContextMenuItem
        {
            Label = label,
            Action = action,
            IconClass = iconClass,
            IsVisible = isVisible
        });
        return this;
    }

    /// <summary>
    /// Adds a divider (separator) to the menu.
    /// </summary>
    public HiggsContextMenuBuilder AddDivider()
    {
        _items.Add(HiggsContextMenuItem.Divider());
        return this;
    }

    /// <summary>
    /// Adds a danger menu item (typically used for delete actions).
    /// </summary>
    public HiggsContextMenuBuilder AddDangerItem(string label, Action action, string? iconClass = null, bool isVisible = true)
    {
        _items.Add(new HiggsContextMenuItem
        {
            Label = label,
            Action = action,
            IconClass = iconClass,
            IsDanger = true,
            IsVisible = isVisible
        });
        return this;
    }

    /// <summary>
    /// Adds a custom menu item.
    /// </summary>
    public HiggsContextMenuBuilder AddCustomItem(HiggsContextMenuItem item)
    {
        _items.Add(item);
        return this;
    }

    /// <summary>
    /// Builds and returns the list of menu items.
    /// </summary>
    public List<HiggsContextMenuItem> Build()
    {
        return _items;
    }

    /// <summary>
    /// Implicit conversion to list of menu items.
    /// </summary>
    public static implicit operator List<HiggsContextMenuItem>(HiggsContextMenuBuilder builder)
    {
        return builder.Build();
    }
}
