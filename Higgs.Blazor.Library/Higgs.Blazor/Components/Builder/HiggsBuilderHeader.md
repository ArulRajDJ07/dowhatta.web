# HiggsBuilderHeader Component

A reusable header component for builder pages that provides a consistent layout with customizable title and action sections.

## Features

- **Toggle Button**: Optional sidebar toggle with customizable icon and title
- **Title Section**: Support for simple text title or custom content via RenderFragment  
- **Actions Section**: Flexible area for action buttons and links
- **Event Handling**: Built-in toggle click event callback
- **No Extra Wrappers**: Renders directly as two sections (left/actions) for seamless integration

## Structure

The component renders two main sections without an outer wrapper:
- `builder-section-left` - Contains toggle button and title
- `builder-section-actions` - Contains action buttons/links

This structure integrates seamlessly with `HiggsBuilderLayout`'s `builder-section-header-global` container.

## Basic Usage

### Simple Title with Actions

```razor
<HiggsBuilderHeader Title="Builder">
    <ActionsContent>
        <a class="builder-action-link" @onclick="SaveDraft">Save Draft</a>
        <a class="builder-action-link" @onclick="Preview">
            <i class="fe fe-eye"></i> Preview
        </a>
    </ActionsContent>
</HiggsBuilderHeader>
```

### With Toggle Button

```razor
<HiggsBuilderHeader ShowToggleButton="true"
                   ToggleIcon="@(IsCollapsed ? "chevron-right" : "chevron-left")"
                   ToggleButtonTitle="@(IsCollapsed ? "Show Panel" : "Hide Panel")"
                   OnToggleClick="ToggleSidebar"
                   Title="Builder">
    <ActionsContent>
        <!-- Your actions here -->
    </ActionsContent>
</HiggsBuilderHeader>
```

### Custom Title Content

```razor
<HiggsBuilderHeader ShowToggleButton="true"
                   ToggleIcon="chevron-left"
                   OnToggleClick="ToggleSidebar">
    <TitleContent>
        <div class="custom-title-layout">
            <i class="fe fe-code"></i>
            <h2>@PageTitle</h2>
            <span class="badge">@Status</span>
        </div>
    </TitleContent>
    <ActionsContent>
        <button class="btn-primary" @onclick="Save">Save</button>
    </ActionsContent>
</HiggsBuilderHeader>
```

## Parameters

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `Title` | `string?` | `null` | Simple text title (ignored if TitleContent is provided) |
| `TitleContent` | `RenderFragment?` | `null` | Custom content for title section |
| `ActionsContent` | `RenderFragment?` | `null` | Custom content for actions section |
| `ShowToggleButton` | `bool` | `false` | Whether to show the toggle button |
| `ToggleIcon` | `string` | `"chevron-left"` | Feather icon name for toggle button |
| `ToggleButtonTitle` | `string` | `"Toggle Panel"` | Tooltip text for toggle button |
| `OnToggleClick` | `EventCallback` | - | Event fired when toggle button is clicked |

## CSS Classes

The component renders these CSS classes:

- `.builder-section-left` - Left section containing toggle and title
- `.builder-section-actions` - Right section for actions
- `.btn-toolbar-icon` - Toggle button styling
- `.builder-section-title` - Default title styling
- `.builder-action-link` - Action link styling (user-defined)

## Examples

### Workflow Builder Header

```razor
<HiggsBuilderHeader ShowToggleButton="true"
                   ToggleIcon="@(IsPanelCollapsed ? "chevron-right" : "chevron-left")"
                   ToggleButtonTitle="@(IsPanelCollapsed ? "Show Workflows" : "Hide Workflows")"
                   OnToggleClick="ToggleWorkflowPanel"
                   Title="Workflow Builder">
    <ActionsContent>
        <a class="builder-action-link" @onclick="SaveWorkflow">Save</a>
        <a class="builder-action-link" @onclick="TestWorkflow">
            <i class="fe fe-play"></i> Test
        </a>
        <a class="builder-action-link" @onclick="DeployWorkflow">
            <i class="fe fe-upload"></i> Deploy
        </a>
    </ActionsContent>
</HiggsBuilderHeader>
```

### Form Builder Header

```razor
<HiggsBuilderHeader ShowToggleButton="true"
                   ToggleIcon="menu"
                   OnToggleClick="ToggleFormLibrary"
                   Title="Form Builder">
    <ActionsContent>
        <a class="builder-action-link" @onclick="SaveForm">Save Draft</a>
        <a class="builder-action-link" @onclick="PreviewForm">
            <i class="fe fe-eye"></i> Preview
        </a>
        <button class="btn-primary" @onclick="PublishForm">Publish</button>
    </ActionsContent>
</HiggsBuilderHeader>
```

### Report Builder Header with Custom Title

```razor
<HiggsBuilderHeader ShowToggleButton="true"
                   ToggleIcon="sidebar"
                   OnToggleClick="ToggleDataSources">
    <TitleContent>
        <div style="display: flex; align-items: center; gap: 12px;">
            <i class="fe fe-bar-chart-2" style="font-size: 20px;"></i>
            <div>
                <h2 class="builder-section-title" style="margin: 0;">@ReportName</h2>
                <small style="color: var(--color-text-secondary);">Last saved: @LastSaved</small>
            </div>
        </div>
    </TitleContent>
    <ActionsContent>
        <a class="builder-action-link" @onclick="ExportReport">
            <i class="fe fe-download"></i> Export
        </a>
        <a class="builder-action-link" @onclick="ShareReport">
            <i class="fe fe-share-2"></i> Share
        </a>
    </ActionsContent>
</HiggsBuilderHeader>
```

## Integration with HiggsBuilderLayout

The component is designed to work seamlessly with `HiggsBuilderLayout`:

```razor
<HiggsBuilderLayout>
    <GlobalHeaderContent>
        <HiggsBuilderHeader ShowToggleButton="true"
                           ToggleIcon="@toggleIcon"
                           OnToggleClick="TogglePanel"
                           Title="@pageTitle">
            <ActionsContent>
                @* Your actions *@
            </ActionsContent>
        </HiggsBuilderHeader>
    </GlobalHeaderContent>
    
    <ExplorerContent>
        @* Explorer content *@
    </ExplorerContent>
    
    <MainContent>
        @* Main content *@
    </MainContent>
</HiggsBuilderLayout>
```

## Styling Customization

You can customize the appearance by targeting the CSS classes or using inline styles:

```razor
<HiggsBuilderHeader Title="Custom Styled Builder">
    <ActionsContent>
        <div style="display: flex; gap: 8px; align-items: center;">
            <span style="color: var(--color-success);">?</span>
            <span>Connected</span>
            <button class="btn-primary">Save</button>
        </div>
    </ActionsContent>
</HiggsBuilderHeader>
```

## Best Practices

1. **Use Title parameter** for simple text titles to maintain consistency
2. **Use TitleContent** only when you need custom layout or additional elements
3. **Keep actions concise** - use icons with tooltips for frequently used actions
4. **Toggle icon consistency** - use "chevron-left/right" for panel toggles, "sidebar" or "menu" for others
5. **Event handling** - Always provide OnToggleClick when ShowToggleButton is true

## Accessibility

- Toggle button includes a `title` attribute for tooltips
- Semantic HTML structure with proper heading hierarchy
- Icon buttons should include aria-labels when used without text

## Browser Compatibility

Compatible with all modern browsers that support:
- Flexbox
- CSS Grid
- ES6+ JavaScript (for Blazor WebAssembly)
