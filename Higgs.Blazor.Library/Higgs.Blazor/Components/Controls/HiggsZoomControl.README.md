# HiggsZoomControl Component

A reusable zoom control component for Blazor applications that provides zoom in, zoom out, reset, fit to screen, and minimap toggle functionality.

## Features

- ? **Zoom In/Out**: Incremental zoom control with configurable steps
- ? **Reset Zoom**: Quick reset to 100% (1.0x)
- ? **Fit to Screen**: Zoom to fit content (default 75%)
- ? **Zoom Level Display**: Shows current zoom percentage
- ? **Minimap Toggle**: Optional minimap toggle button
- ? **Configurable Limits**: Set min/max zoom levels
- ? **Programmatic Control**: Public methods for external control
- ? **Responsive Design**: Adapts to mobile screens
- ? **Theme Support**: Dark mode and custom theme support
- ? **Accessibility**: Proper tooltips and keyboard support

## Installation

The component is part of the `Higgs.Blazor` library under `Higgs.Blazor.Components.Controls` namespace.

## Usage

### Basic Example

```razor
@using Higgs.Blazor.Components.Controls

<div class="canvas-wrapper">
    <HiggsZoomControl ZoomLevel="@zoomLevel"
                      OnZoomChanged="HandleZoomChanged" />

    <div style="transform: scale(@zoomLevel)">
        <!-- Your zoomable content here -->
    </div>
</div>

@code {
    private double zoomLevel = 1.0;

    private void HandleZoomChanged(double newZoom)
    {
        zoomLevel = newZoom;
    }
}
```

### Advanced Example with All Options

```razor
<HiggsZoomControl ZoomLevel="@zoomLevel"
                  MinZoom="0.1"
                  MaxZoom="3.0"
                  ZoomStep="0.25"
                  ZoomToFitLevel="0.5"
                  ShowMinimapToggle="true"
                  OnZoomChanged="HandleZoomChanged"
                  OnMinimapToggle="HandleMinimapToggle"
                  ZoomInTitle="Zoom In (Ctrl++)"
                  ZoomOutTitle="Zoom Out (Ctrl+-)"
                  ResetZoomTitle="Reset to 100% (Ctrl+0)"
                  ZoomToFitTitle="Fit to Screen (Ctrl+F)"
                  MinimapToggleTitle="Toggle Overview Map" />

@code {
    private double zoomLevel = 1.0;

    private void HandleZoomChanged(double newZoom)
    {
        zoomLevel = newZoom;
        Console.WriteLine($"Zoom changed to: {newZoom * 100}%");
    }

    private void HandleMinimapToggle()
    {
        // Handle minimap visibility toggle
    }
}
```

### Programmatic Control

```razor
<HiggsZoomControl @ref="zoomControl"
                  ZoomLevel="@zoomLevel"
                  OnZoomChanged="HandleZoomChanged" />

<button @onclick="() => zoomControl?.ZoomIn()">Zoom In</button>
<button @onclick="() => zoomControl?.ZoomOut()">Zoom Out</button>
<button @onclick="() => zoomControl?.ResetZoom()">Reset</button>
<button @onclick="() => zoomControl?.SetZoomLevel(0.5)">50%</button>

@code {
    private HiggsZoomControl? zoomControl;
    private double zoomLevel = 1.0;

    private void HandleZoomChanged(double newZoom)
    {
        zoomLevel = newZoom;
    }
}
```

## Parameters

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `ZoomLevel` | `double` | `1.0` | Current zoom level (0.25 to 2.0) |
| `MinZoom` | `double` | `0.25` | Minimum zoom level allowed |
| `MaxZoom` | `double` | `2.0` | Maximum zoom level allowed |
| `ZoomStep` | `double` | `0.1` | Zoom increment/decrement step |
| `ZoomToFitLevel` | `double` | `0.75` | Zoom level for "Fit to screen" |
| `ShowMinimapToggle` | `bool` | `true` | Whether to show minimap toggle button |
| `OnZoomChanged` | `EventCallback<double>` | - | Event raised when zoom level changes |
| `OnMinimapToggle` | `EventCallback` | - | Event raised when minimap toggle is clicked |
| `ZoomInTitle` | `string` | `"Zoom in"` | Tooltip for Zoom In button |
| `ZoomOutTitle` | `string` | `"Zoom out"` | Tooltip for Zoom Out button |
| `ResetZoomTitle` | `string` | `"Reset zoom"` | Tooltip for Reset button |
| `ZoomToFitTitle` | `string` | `"Fit to screen"` | Tooltip for Fit to Screen button |
| `MinimapToggleTitle` | `string` | `"Toggle minimap"` | Tooltip for Minimap toggle button |
| `AdditionalAttributes` | `Dictionary<string, object>?` | `null` | Additional HTML attributes |

## Public Methods

| Method | Description |
|--------|-------------|
| `Task ZoomIn()` | Zoom in by one step |
| `Task ZoomOut()` | Zoom out by one step |
| `Task ResetZoom()` | Reset zoom to 100% (1.0) |
| `Task ZoomToFit()` | Zoom to fit level |
| `Task SetZoomLevel(double level)` | Set a specific zoom level |

## CSS Classes

The component uses the following CSS classes:

- `.zoom-controls-panel` - Main container
- `.zoom-control-btn` - Individual button
- `.zoom-level-display` - Zoom percentage display

All styles are defined in `Higgs.Blazor/wwwroot/css/components/zoom-control.css`.

## Styling

### Custom Positioning

```razor
<HiggsZoomControl ZoomLevel="@zoomLevel"
                  OnZoomChanged="HandleZoomChanged"
                  style="top: 10px; left: 10px;" />
```

### Custom Theme Colors

```css
[data-theme="custom"] .zoom-controls-panel {
    background: #your-color;
    border: 1px solid #your-border-color;
}

[data-theme="custom"] .zoom-control-btn:hover {
    border-color: #your-accent-color;
    color: #your-accent-color;
}
```

## Browser Support

- ? Chrome/Edge (latest)
- ? Firefox (latest)
- ? Safari (latest)
- ? Mobile browsers

## Accessibility

- All buttons have proper `title` attributes for tooltips
- Keyboard navigation supported
- ARIA labels can be added via `AdditionalAttributes`

## Example: Integration with Canvas

```razor
@using Higgs.Blazor.Components.Controls

<div class="canvas-container">
    <HiggsZoomControl @ref="zoomControl"
                      ZoomLevel="@zoomLevel"
                      OnZoomChanged="HandleZoomChanged"
                      OnMinimapToggle="ToggleMinimap" />

    <div class="canvas-content" 
         style="transform: scale(@zoomLevel); transform-origin: center top;">
        <!-- Your content here -->
    </div>

    @if (showMinimap)
    {
        <div class="minimap-panel">
            <!-- Minimap content -->
        </div>
    }
</div>

@code {
    private HiggsZoomControl? zoomControl;
    private double zoomLevel = 1.0;
    private bool showMinimap = false;

    private void HandleZoomChanged(double newZoom)
    {
        zoomLevel = newZoom;
    }

    private void ToggleMinimap()
    {
        showMinimap = !showMinimap;
    }

    protected override void OnInitialized()
    {
        // Optional: Add keyboard shortcuts
        // Ctrl+Plus -> Zoom In
        // Ctrl+Minus -> Zoom Out
        // Ctrl+0 -> Reset
    }
}
```

## Migration from Inline Implementation

**Before:**
```razor
<div class="zoom-controls-panel">
    <button @onclick="ZoomIn">+</button>
    <button @onclick="ZoomOut">-</button>
    <button @onclick="ResetZoom">Reset</button>
</div>

@code {
    private double zoomLevel = 1.0;
    
    private void ZoomIn() { /* ... */ }
    private void ZoomOut() { /* ... */ }
    private void ResetZoom() { /* ... */ }
}
```

**After:**
```razor
<HiggsZoomControl ZoomLevel="@zoomLevel"
                  OnZoomChanged="@((z) => zoomLevel = z)" />

@code {
    private double zoomLevel = 1.0;
}
```

## License

Part of the Higgs.Blazor component library.

## Version History

- **1.0.0** - Initial release
  - Basic zoom controls
  - Minimap toggle
  - Responsive design
  - Theme support
