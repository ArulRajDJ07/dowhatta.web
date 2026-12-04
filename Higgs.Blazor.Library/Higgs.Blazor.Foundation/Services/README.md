# LayoutManagerService

## Overview

`LayoutManagerService` is a centralized state management service for controlling layout elements such as loading indicators and breadcrumb navigation across Blazor applications. It eliminates circular dependencies between components by using the Observer pattern and dependency injection.

## Location

**Namespace**: `Higgs.Blazor.Foundation.Services`  
**Assembly**: `Higgs.Blazor.Foundation`

## Purpose

- **Decouple Layout Logic**: Removes direct dependencies between page components and layout components
- **Centralized State**: Single source of truth for layout state
- **Reusable**: Can be used across different products and applications
- **Event-Driven**: Automatic UI updates through the Observer pattern
- **Type-Safe**: Strongly-typed API with XML documentation

## Features

### Loading State Management
- Show/hide full-page loading indicators
- Update loading progress (0-100%)
- Display custom loading messages
- Support for custom content in loader
- Progress validation (auto-clamps to 0-100 range)

### Breadcrumb Management
- Set breadcrumb title
- Manage action buttons (RenderFragment)
- Update actions independently
- Clear breadcrumb state

### Event System
- `OnLoadingStateChanged` - Triggered when loading state changes
- `OnBreadcrumbChanged` - Triggered when breadcrumb state changes
- `OnStateChanged` - Triggered on any state change (combined event)

## Installation

### 1. Register the Service

Add to your `Program.cs`:

```csharp
using Higgs.Blazor.Foundation.Services;

builder.Services.AddScoped<LayoutManagerService>();
```

### 2. Subscribe in Layout Component

In your layout component (e.g., `MainLayout.razor` or `StudioLayout.razor`):

```razor
@inject LayoutManagerService LayoutManager
@implements IDisposable

@if (LayoutManager.IsLoading)
{
    <HiggsLoader Type="HiggsLoaderType.FullPage"
                 Size="HiggsLoaderSize.Large"
                 Message="@LayoutManager.LoadingMessage"
                 ShowProgress="true"
                 Progress="@LayoutManager.LoadingProgress">
        <CustomContent>
            @if (LayoutManager.CustomLoadingContent != null)
            {
                @LayoutManager.CustomLoadingContent
            }
        </CustomContent>
    </HiggsLoader>
}
else
{
    <!-- Your layout content -->
    <Breadcrumb Title="@LayoutManager.BreadcrumbTitle"
                ActionButtons="@LayoutManager.BreadcrumbActions" />
    
    @Body
}

@code {
    protected override void OnInitialized()
    {
        // Subscribe to state changes
        LayoutManager.OnStateChanged += StateHasChanged;
    }

    public void Dispose()
    {
        // Unsubscribe to prevent memory leaks
        LayoutManager.OnStateChanged -= StateHasChanged;
    }
}
```

### 3. Use in Pages

In your page components:

```razor
@page "/products"
@inject LayoutManagerService LayoutManager
@implements IDisposable

@code {
    protected override async Task OnInitializedAsync()
    {
        // Show loading
        LayoutManager.ShowLoading("Loading products...", 0);
        
        try
        {
            // Update progress
            LayoutManager.UpdateLoadingProgress("Fetching data...", 50);
            await LoadDataAsync();
            
            LayoutManager.UpdateLoadingProgress("Processing...", 80);
            await ProcessDataAsync();
            
            // Set breadcrumb
            LayoutManager.SetBreadcrumb("Products", 
                @<div>
                    <button @onclick="Save">Save</button>
                    <button @onclick="Publish">Publish</button>
                </div>
            );
        }
        finally
        {
            LayoutManager.HideLoading();
        }
    }
    
    public void Dispose()
    {
        // Clean up breadcrumb when leaving page
        LayoutManager.ClearBreadcrumb();
    }
}
```

## API Reference

### Loading Methods

#### `ShowLoading(string message, int progress, RenderFragment? customContent)`
Shows the loading indicator.

**Parameters:**
- `message` - Loading message (default: "Loading...")
- `progress` - Progress percentage 0-100 (default: 0)
- `customContent` - Optional custom content to display

**Example:**
```csharp
LayoutManager.ShowLoading("Initializing...", 0);

// With custom content
LayoutManager.ShowLoading("Loading...", 50, 
    @<h3>Please wait while we prepare your data</h3>
);
```

#### `UpdateLoadingProgress(string message, int progress)`
Updates the loading progress without hiding the loader.

**Parameters:**
- `message` - Updated loading message
- `progress` - Updated progress percentage 0-100

**Example:**
```csharp
LayoutManager.UpdateLoadingProgress("Processing items...", 75);
```

#### `HideLoading()`
Hides the loading indicator and resets state.

**Example:**
```csharp
LayoutManager.HideLoading();
```

### Breadcrumb Methods

#### `SetBreadcrumb(string title, RenderFragment? actionButtons)`
Sets the breadcrumb title and optional action buttons.

**Parameters:**
- `title` - Breadcrumb title
- `actionButtons` - Optional action buttons (RenderFragment)

**Example:**
```csharp
LayoutManager.SetBreadcrumb("Product Builder", 
    @<div>
        <button @onclick="SaveDraft">Save Draft</button>
        <button @onclick="Publish">Publish</button>
    </div>
);
```

#### `SetBreadcrumbActions(RenderFragment? actionButtons)`
Updates only the action buttons without changing the title.

**Example:**
```csharp
LayoutManager.SetBreadcrumbActions(
    @<button @onclick="Save">Save</button>
);
```

#### `ClearBreadcrumb()`
Clears the breadcrumb title and actions.

**Example:**
```csharp
LayoutManager.ClearBreadcrumb();
```

### Utility Methods

#### `Reset()`
Resets all layout state (loading and breadcrumb).

**Example:**
```csharp
LayoutManager.Reset();
```

## Properties

### Loading Properties

| Property | Type | Description |
|----------|------|-------------|
| `IsLoading` | `bool` | Whether loading indicator is visible |
| `LoadingMessage` | `string` | Current loading message |
| `LoadingProgress` | `int` | Current progress (0-100) |
| `CustomLoadingContent` | `RenderFragment?` | Custom content in loader |

### Breadcrumb Properties

| Property | Type | Description |
|----------|------|-------------|
| `BreadcrumbTitle` | `string` | Current breadcrumb title |
| `BreadcrumbActions` | `RenderFragment?` | Current action buttons |

## Events

### `OnLoadingStateChanged`
Triggered when loading state changes (show/hide/update).

```csharp
LayoutManager.OnLoadingStateChanged += () => {
    Console.WriteLine($"Loading: {LayoutManager.IsLoading}");
};
```

### `OnBreadcrumbChanged`
Triggered when breadcrumb state changes.

```csharp
LayoutManager.OnBreadcrumbChanged += () => {
    Console.WriteLine($"Breadcrumb: {LayoutManager.BreadcrumbTitle}");
};
```

### `OnStateChanged`
Triggered on any state change (loading or breadcrumb).

```csharp
LayoutManager.OnStateChanged += StateHasChanged;
```

## Advanced Usage

### Multi-Step Loading with Progress

```csharp
protected override async Task OnInitializedAsync()
{
    LayoutManager.ShowLoading("Starting...", 0);
    
    try
    {
        var steps = new[]
        {
            (20, "Loading products..."),
            (40, "Loading categories..."),
            (60, "Loading suppliers..."),
            (80, "Processing data..."),
            (100, "Complete!")
        };
        
        foreach (var (progress, message) in steps)
        {
            LayoutManager.UpdateLoadingProgress(message, progress);
            await Task.Delay(500); // Your actual work here
        }
        
        LayoutManager.SetBreadcrumb("Dashboard");
    }
    finally
    {
        LayoutManager.HideLoading();
    }
}
```

### Conditional Action Buttons

```csharp
private void UpdateBreadcrumbActions()
{
    if (HasUnsavedChanges)
    {
        LayoutManager.SetBreadcrumbActions(
            @<div>
                <button @onclick="Save" class="btn-primary">Save</button>
                <button @onclick="Discard" class="btn-secondary">Discard</button>
            </div>
        );
    }
    else
    {
        LayoutManager.SetBreadcrumbActions(null);
    }
}
```

### Custom Loading Content

```csharp
LayoutManager.ShowLoading("Processing...", 50,
    @<div class="custom-loader-content">
        <h3>Complex Operation in Progress</h3>
        <p>This may take several minutes...</p>
        <ul>
            <li>Step 1: Complete ?</li>
            <li>Step 2: In Progress...</li>
            <li>Step 3: Pending</li>
        </ul>
    </div>
);
```

### Selective Event Subscription

```csharp
protected override void OnInitialized()
{
    // Subscribe only to loading changes
    LayoutManager.OnLoadingStateChanged += HandleLoadingChange;
    
    // Subscribe only to breadcrumb changes
    LayoutManager.OnBreadcrumbChanged += HandleBreadcrumbChange;
}

private void HandleLoadingChange()
{
    Console.WriteLine($"Loading state: {LayoutManager.IsLoading}");
    StateHasChanged();
}

private void HandleBreadcrumbChange()
{
    Console.WriteLine($"Breadcrumb: {LayoutManager.BreadcrumbTitle}");
    StateHasChanged();
}

public void Dispose()
{
    LayoutManager.OnLoadingStateChanged -= HandleLoadingChange;
    LayoutManager.OnBreadcrumbChanged -= HandleBreadcrumbChange;
}
```

## Best Practices

### 1. Always Dispose
Always implement `IDisposable` and clean up event handlers and breadcrumbs:

```csharp
@implements IDisposable

public void Dispose()
{
    LayoutManager.OnStateChanged -= StateHasChanged;
    LayoutManager.ClearBreadcrumb();
}
```

### 2. Use Try-Finally for Loading
Always hide loading in a `finally` block:

```csharp
try
{
    LayoutManager.ShowLoading("Loading...");
    await LoadDataAsync();
}
finally
{
    LayoutManager.HideLoading();
}
```

### 3. Clear Breadcrumb on Navigation
Clear breadcrumb when leaving a page:

```csharp
public void Dispose()
{
    LayoutManager.ClearBreadcrumb();
}
```

### 4. Validate Progress
Progress is automatically clamped to 0-100 range, but it's good practice to pass valid values:

```csharp
// Good
LayoutManager.UpdateLoadingProgress("Loading...", 75);

// Also works, but will be clamped to 100
LayoutManager.UpdateLoadingProgress("Loading...", 150);
```

### 5. Use Descriptive Messages
Use clear, user-friendly messages:

```csharp
// Good
LayoutManager.ShowLoading("Loading product catalog...", 0);

// Less helpful
LayoutManager.ShowLoading("Loading...", 0);
```

## Migration Guide

### From Separate Services

If you're migrating from `LoadingService` and `BreadcrumbService`:

**Before:**
```csharp
@inject LoadingService LoadingService
@inject BreadcrumbService BreadcrumbService

LoadingService.Show("Loading...", 0);
LoadingService.UpdateProgress("Processing...", 50);
LoadingService.Hide();

BreadcrumbService.SetBreadcrumb("Title", actions);
BreadcrumbService.ClearBreadcrumb();
```

**After:**
```csharp
@inject LayoutManagerService LayoutManager

LayoutManager.ShowLoading("Loading...", 0);
LayoutManager.UpdateLoadingProgress("Processing...", 50);
LayoutManager.HideLoading();

LayoutManager.SetBreadcrumb("Title", actions);
LayoutManager.ClearBreadcrumb();
```

### Update Service Registration

**Before:**
```csharp
builder.Services.AddScoped<LoadingService>();
builder.Services.AddScoped<BreadcrumbService>();
```

**After:**
```csharp
builder.Services.AddScoped<LayoutManagerService>();
```

## Benefits

? **Single Service** - One service instead of multiple  
? **No Circular Dependencies** - Clean architecture  
? **Reusable** - Use across different products  
? **Type-Safe** - Compile-time safety  
? **Well-Documented** - XML comments and comprehensive docs  
? **Event-Driven** - Automatic UI updates  
? **Flexible Events** - Subscribe to specific changes or all changes  
? **Progress Validation** - Auto-clamps progress to valid range  
? **Easy Testing** - Service can be easily mocked  

## Examples in the Wild

Common patterns used by major frameworks:

- **Azure Portal** - Uses similar layout management for loading states
- **Visual Studio Code** - StatusBar and Notification APIs
- **Material-UI (React)** - useMediaQuery, useTheme hooks for layout
- **Angular Material** - MatSnackBar, MatDialog services
- **Blazor FluentUI** - Dialog and Message services

## Support

For issues, questions, or contributions, please contact the Higgs.Blazor team or submit an issue to the repository.
