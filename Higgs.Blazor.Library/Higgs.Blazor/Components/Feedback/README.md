# Higgs.Blazor Feedback Components

This folder contains feedback components that provide visual feedback to users about the state of the application.

## Components

### HiggsToast

A modern, Azure-style toast notification component for displaying temporary messages to users.

#### Features

- **Multiple Types**: Success, Error, Warning, and Info notifications
- **Auto-Close**: Configurable auto-close duration
- **Theme Support**: Light and Dark theme support
- **Customizable Icons**: Default icons or custom icons
- **Optional Close Button**: Manual dismissal option
- **Smooth Animations**: Slide-in and fade-out animations
- **Responsive**: Works across all device sizes

#### Quick Start

```razor
@using Higgs.Blazor.Components.Feedback

<HiggsToast Type="HiggsToastType.Success"
            Message="@ToastMessage"
            IsVisible="@ShowToast"
            AutoCloseDuration="3000" />
```

#### Toast Types

- **Success**: Green color scheme with check-circle icon
- **Error**: Red color scheme with x-circle icon
- **Warning**: Orange color scheme with alert-triangle icon
- **Info**: Blue color scheme with info icon

#### Parameters

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `Type` | `HiggsToastType` | `Success` | The type of toast notification |
| `Message` | `string` | `""` | The message to display |
| `IsVisible` | `bool` | `false` | Whether the toast is visible |
| `IsVisibleChanged` | `EventCallback<bool>` | - | Event callback when visibility changes |
| `IconCss` | `string?` | `null` | Custom icon CSS class (auto-detected if null) |
| `ShowCloseButton` | `bool` | `false` | Whether to show close button |
| `AutoCloseDuration` | `int` | `3000` | Auto-close duration in ms (0 to disable) |
| `CssClass` | `string?` | `null` | Additional CSS classes |
| `Style` | `string?` | `null` | Inline styles |
| `OnClose` | `EventCallback` | - | Event callback when toast is closed |

#### Examples

**Success Notification**
```razor
@if (ShowSuccessToast)
{
    <HiggsToast Type="HiggsToastType.Success"
                Message="Workflow saved successfully!"
                IsVisible="@ShowSuccessToast"
                AutoCloseDuration="3000" />
}

@code {
    private bool ShowSuccessToast = false;

    private async Task SaveWorkflow()
    {
        // Save logic...
        ShowSuccessToast = true;
        await InvokeAsync(StateHasChanged);
    }
}
```

**Error Notification with Close Button**
```razor
<HiggsToast Type="HiggsToastType.Error"
            Message="Failed to save workflow. Please try again."
            IsVisible="@ShowErrorToast"
            ShowCloseButton="true"
            AutoCloseDuration="0"
            OnClose="HandleToastClose" />
```

**Warning Notification with Custom Icon**
```razor
<HiggsToast Type="HiggsToastType.Warning"
            Message="Changes have not been saved."
            IconCss="fe fe-alert-circle"
            IsVisible="@ShowWarningToast"
            AutoCloseDuration="5000" />
```

**Programmatic Control**
```razor
<HiggsToast @ref="toastRef"
            Type="HiggsToastType.Info"
            Message="@toastMessage"
            IsVisible="false" />

@code {
    private HiggsToast? toastRef;
    private string toastMessage = "";

    private async Task ShowNotification(string message)
    {
        toastMessage = message;
        if (toastRef != null)
        {
            await toastRef.Show();
        }
    }

    private async Task HideNotification()
    {
        if (toastRef != null)
        {
            await toastRef.Hide();
        }
    }
}
```

#### Best Practices

1. Use **Success** for confirming successful operations (saves, updates, etc.)
2. Use **Error** for critical failures that need immediate attention
3. Use **Warning** for non-critical issues or cautionary messages
4. Use **Info** for general informational messages
5. Keep messages concise and actionable
6. Set appropriate auto-close durations (3-5 seconds for info/success, longer or manual close for errors)
7. Position toasts at top-right for non-intrusive notifications
8. Consider using close buttons for important messages that users should acknowledge

### HiggsLoader

A reusable loading indicator component for Blazor applications with support for various display types, sizes, progress tracking, and custom content.

#### Features

- **Multiple Types**: Inline, Section, Overlay, and Full-Page loaders
- **Flexible Sizing**: Small, Medium, Large, and Extra Large options
- **Theme Support**: Light (default) and Dark theme options
- **Progress Tracking**: Optional progress bar with percentage display
- **Custom Content**: Support for additional custom content
- **Responsive**: Works across all device sizes
- **Customizable**: Custom CSS classes and styles

#### Quick Start

```razor
@using Higgs.Blazor.Components.Feedback

@if (IsLoadingData)
{
    <HiggsLoader Type="HiggsLoaderType.Section"
                Size="HiggsLoaderSize.Medium"
                Theme="HiggsLoaderTheme.Light"
                Message="Loading products..." />
}
```

#### Loader Types

- **Inline**: Appears inline with content flow
- **Section**: Covers a specific section/container
- **Overlay**: Covers content with semi-transparent overlay
- **FullPage**: Covers entire viewport

#### Parameters

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `Type` | `HiggsLoaderType` | `Inline` | The display type of the loader |
| `Size` | `HiggsLoaderSize` | `Medium` | Size of the spinner icon |
| `Theme` | `HiggsLoaderTheme` | `Light` | Theme of the loader (Light or Dark) |
| `Message` | `string` | `""` | Loading message to display |
| `ShowProgress` | `bool` | `false` | Show progress bar |
| `Progress` | `int` | `0` | Progress percentage (0-100) |
| `ShowProgressText` | `bool` | `true` | Show progress percentage text |
| `SpinnerIcon` | `string` | `"fe fe-loader"` | CSS class for spinner icon |
| `CustomContent` | `RenderFragment?` | `null` | Custom content to display |
| `CssClass` | `string?` | `null` | Additional CSS classes |
| `Style` | `string?` | `null` | Inline styles |

#### Examples

**Section Loader (Sidebar/Panel) - Light Theme**
```razor
<HiggsLoader Type="HiggsLoaderType.Section"
            Size="HiggsLoaderSize.Medium"
            Theme="HiggsLoaderTheme.Light"
            Message="Loading products..." />
```

**Section Loader - Dark Theme**
```razor
<HiggsLoader Type="HiggsLoaderType.Section"
            Size="HiggsLoaderSize.Medium"
            Theme="HiggsLoaderTheme.Dark"
            Message="Loading products..." />
```

**Full Page Loader with Progress**
```razor
<HiggsLoader Type="HiggsLoaderType.FullPage"
            Size="HiggsLoaderSize.Large"
            Theme="HiggsLoaderTheme.Light"
            Message="@LoadingMessage"
            ShowProgress="true"
            Progress="@LoadingProgress">
    <CustomContent>
        <h3>Loading Hierarchy</h3>
    </CustomContent>
</HiggsLoader>
```

**Inline Loader**
```razor
<button class="btn btn-primary" @onclick="Save" disabled="@IsSaving">
    @if (IsSaving)
    {
        <HiggsLoader Type="HiggsLoaderType.Inline"
                    Size="HiggsLoaderSize.Small"
                    Theme="HiggsLoaderTheme.Light"
                    Message="Saving..." />
    }
    else
    {
        <span>Save</span>
    }
</button>
```

#### Theme Options

The loader supports two theme modes:

- **Light Theme** (Default): Light background with dark text, suitable for light-themed applications
- **Dark Theme**: Dark background with light text, suitable for dark-themed applications

```razor
<!-- Light Theme (Default) -->
<HiggsLoader Theme="HiggsLoaderTheme.Light" Message="Loading..." />

<!-- Dark Theme -->
<HiggsLoader Theme="HiggsLoaderTheme.Dark" Message="Loading..." />
```

#### Best Practices

1. Use `Section` type for loading data within a specific panel or container
2. Use `FullPage` or `Overlay` for loading operations that block the entire application
3. Use `Inline` for button loading states or inline operations
4. Always provide a descriptive `Message` for accessibility
5. Use `ShowProgress` when loading operations have trackable progress
6. Match the loader theme to your application's current theme for consistency
