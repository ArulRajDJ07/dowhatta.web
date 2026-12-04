# HiggsWorkflowBuilder Component

## Overview

`HiggsWorkflowBuilder` is a reusable Blazor component for building and visualizing workflow definitions with triggers and actions. It provides a clean, intuitive UI for creating event-driven workflows similar to automation platforms like Zapier or Microsoft Power Automate.

## Features

- ? Generic component supporting any trigger/action types
- ? Collapsible event sections for better organization
- ? Delete event functionality via context menu
- ? Empty state with customizable template
- ? Visual event/trigger cards with icons
- ? Action lists within each trigger
- ? Inline action addition
- ? Context menus for triggers and actions
- ? Additional content support (e.g., rules section)
- ? Fully customizable via parameters and templates
- ? Responsive design
- ? Accessibility-friendly

## Installation

### 1. Add Project Reference

```xml
<ItemGroup>
    <ProjectReference Include="..\..\Higgs.Blazor.Library\Higgs.Blazor\Higgs.Blazor.csproj" />
    <ProjectReference Include="..\..\Higgs.Blazor.Library\Higgs.Blazor.Theme\Higgs.Blazor.Theme.csproj" />
</ItemGroup>
```

### 2. Include CSS

Add to your `index.html` or `App.razor`:

```html
<link href="_content/Higgs.Blazor.Theme/css/components/workflow-builder.css" rel="stylesheet" />
```

### 3. Add Using Statements

```razor
@using Higgs.Blazor.Components.Builder
@using Higgs.Blazor.Models
```

## Basic Usage

### Simple Example

```razor
@page "/workflow-builder-demo"
@using Higgs.Blazor.Components.Builder
@using Higgs.Blazor.Models

<HiggsWorkflowBuilder TTrigger="MyTrigger"
                     TAction="MyAction"
                     WorkflowTriggers="@triggers"
                     GetTriggerActions="@(t => t.Actions)"
                     GetTriggerName="@(t => t.Name)"
                     GetTriggerIcon="@(t => t.Icon)"
                     GetActionLabel="@(a => a.Label)"
                     GetActionIcon="@(a => a.Icon)"
                     OnAddTrigger="HandleAddTrigger"
                     OnActionClick="HandleActionClick" />

@code {
    public class MyTrigger
    {
        public string Name { get; set; }
        public string Icon { get; set; }
        public List<MyAction> Actions { get; set; } = new();
    }

    public class MyAction
    {
        public string Label { get; set; }
        public string Icon { get; set; }
    }

    private List<MyTrigger> triggers = new()
    {
        new MyTrigger
        {
            Name = "On Load",
            Icon = "fe-zap",
            Actions = new()
            {
                new MyAction { Label = "Call API", Icon = "fe-database" },
                new MyAction { Label = "Set Value", Icon = "fe-edit-2" }
            }
        }
    };

    private void HandleAddTrigger() => Console.WriteLine("Add trigger");
    private void HandleActionClick(MyAction action) => Console.WriteLine($"Clicked: {action.Label}");
}
```

## Component Parameters

### Required Parameters

| Parameter | Type | Description |
|-----------|------|-------------|
| `TTrigger` | Generic Type | The type of trigger/event object |
| `TAction` | Generic Type | The type of action object |
| `GetTriggerActions` | `Func<TTrigger, IEnumerable<TAction>>` | Function to extract actions from a trigger |
| `GetTriggerName` | `Func<TTrigger, string>` | Function to get trigger display name |
| `GetActionLabel` | `Func<TAction, string>` | Function to get action display label |

### Optional Parameters

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `WorkflowTriggers` | `IEnumerable<TTrigger>` | `null` | Collection of workflow triggers |
| `GetTriggerId` | `Func<TTrigger, string>` | `null` | Function to get trigger unique ID |
| `GetTriggerDescription` | `Func<TTrigger, string>` | `null` | Function to get trigger description |
| `GetTriggerIcon` | `Func<TTrigger, string>` | `null` | Function to get trigger icon class |
| `GetTriggerExpanded` | `Func<TTrigger, bool>` | `null` | Function to get trigger expanded state |
| `GetTriggerContextMenuItems` | `Func<TTrigger, List<HiggsContextMenuItem>>` | `null` | Function to get trigger context menu items |
| `GetActionDescription` | `Func<TAction, string>` | `null` | Function to get action description |
| `GetActionIcon` | `Func<TAction, string>` | `null` | Function to get action icon class |
| `ShowTriggerMenu` | `bool` | `true` | Show/hide trigger menu button |
| `ShowTriggerContextMenu` | `bool` | `true` | Show/hide trigger context menu |
| `ShowActionMenu` | `bool` | `true` | Show/hide action menu button |

### Templates

| Parameter | Type | Description |
|-----------|------|-------------|
| `ActionTemplate` | `RenderFragment<TAction>` | Custom template for rendering actions |
| `EmptyTemplate` | `RenderFragment` | Template shown when workflow is empty |
| `AdditionalContent` | `RenderFragment` | Additional content after triggers (e.g., rules) |

### Events

| Event | Type | Description |
|-------|------|-------------|
| `OnAddTrigger` | `EventCallback` | Raised when add trigger button clicked |
| `OnAddAction` | `EventCallback` | Raised when add action button clicked (no context) |
| `OnAddActionToTrigger` | `EventCallback<TTrigger>` | Raised when adding action to specific trigger |
| `OnTriggerExpandToggle` | `EventCallback<TTrigger>` | Raised when trigger collapse/expand state changes |
| `OnTriggerMenuClick` | `EventCallback<TTrigger>` | Raised when trigger menu clicked |
| `OnTriggerContextMenuItemClick` | `EventCallback<(TTrigger, HiggsContextMenuItem)>` | Raised when trigger context menu item clicked |
| `OnActionClick` | `EventCallback<TAction>` | Raised when action clicked |
| `OnActionMenuClick` | `EventCallback<TAction>` | Raised when action menu clicked |

## Advanced Usage

### Delete Event Functionality

The component supports deleting events through a context menu. When you click the menu button on an event card, a context menu appears with a "Delete Event" option.

```razor
@page "/workflow-with-delete"
@using DoWhatta.Web.Products.Studio.Models
@using Higgs.Blazor.Models

<HiggsWorkflowBuilder TTrigger="WorkflowTrigger"
                     TAction="WorkflowAction"
                     WorkflowTriggers="@workflowTriggers"
                     GetTriggerActions="@(t => t.Actions)"
                     GetTriggerId="@(t => t.Id)"
                     GetTriggerName="@(t => t.Name)"
                     GetTriggerExpanded="@(t => t.IsExpanded)"
                     GetTriggerContextMenuItems="@GetTriggerContextMenuItems"
                     GetActionLabel="@(a => GetActionLabel(a))"
                     ShowTriggerMenu="true"
                     ShowTriggerContextMenu="true"
                     OnTriggerExpandToggle="HandleTriggerExpandToggle"
                     OnTriggerContextMenuItemClick="HandleTriggerContextMenuItemClick"
                     OnAddTrigger="ShowTriggerSelection"
                     OnActionClick="EditAction" />

@code {
    private List<WorkflowTrigger> workflowTriggers = new();

    private List<HiggsContextMenuItem> GetTriggerContextMenuItems(WorkflowTrigger trigger)
    {
        return new List<HiggsContextMenuItem>
        {
            new HiggsContextMenuItem
            {
                Label = "Delete Event",
                IconClass = "fe fe-trash-2",
                IsDanger = true,
                Action = () => DeleteTrigger(trigger)
            }
        };
    }

    private void HandleTriggerContextMenuItemClick((WorkflowTrigger trigger, HiggsContextMenuItem item) data)
    {
        data.item.Action?.Invoke();
    }

    private void DeleteTrigger(WorkflowTrigger trigger)
    {
        workflowTriggers.Remove(trigger);
        StateHasChanged();
    }

    private void HandleTriggerExpandToggle(WorkflowTrigger trigger)
    {
        trigger.IsExpanded = !trigger.IsExpanded;
        StateHasChanged();
    }
}
```

**Key Points:**
- Set `GetTriggerId` parameter to provide unique IDs for triggers
- Set `GetTriggerContextMenuItems` to define menu items (including delete)
- Handle `OnTriggerContextMenuItemClick` event to process menu actions
- The delete option appears in red (danger style) for visual emphasis
- You can add additional menu items like "Edit", "Duplicate", etc.

### Collapsible Event Sections

The component supports collapsible event sections to improve organization and reduce clutter when working with multiple events. Each event card can be collapsed or expanded independently.

```razor
@page "/workflow-with-collapse"
@using DoWhatta.Web.Products.Studio.Models

<HiggsWorkflowBuilder TTrigger="WorkflowTrigger"
                     TAction="WorkflowAction"
                     WorkflowTriggers="@workflowTriggers"
                     GetTriggerActions="@(t => t.Actions)"
                     GetTriggerName="@(t => t.Name)"
                     GetTriggerDescription="@(t => t.Description)"
                     GetTriggerIcon="@(t => t.Icon)"
                     GetTriggerExpanded="@(t => t.IsExpanded)"
                     GetActionLabel="@(a => GetActionTemplate(a).Label)"
                     GetActionIcon="@(a => GetActionTemplate(a).Icon)"
                     OnTriggerExpandToggle="HandleTriggerExpandToggle"
                     OnAddTrigger="ShowTriggerSelection"
                     OnActionClick="EditAction" />

@code {
    private List<WorkflowTrigger> workflowTriggers = new();

    private void HandleTriggerExpandToggle(WorkflowTrigger trigger)
    {
        trigger.IsExpanded = !trigger.IsExpanded;
        StateHasChanged();
    }
}
```

**Key Points:**
- Set `GetTriggerExpanded` parameter to specify which triggers are expanded
- Handle `OnTriggerExpandToggle` event to update the expanded state
- New triggers should default to `IsExpanded = true` for better UX
- Collapsed events show only the header without actions

### With Studio Workflow Models

```razor
@page "/studio-workflow"
@using DoWhatta.Web.Products.Studio.Models

<HiggsWorkflowBuilder TTrigger="WorkflowTriggerWithActions"
                     TAction="WorkflowAction"
                     WorkflowTriggers="@workflowTriggers"
                     GetTriggerActions="@(t => t.Actions)"
                     GetTriggerName="@(t => t.Name)"
                     GetTriggerDescription="@(t => t.Description)"
                     GetTriggerIcon="@(t => t.Icon)"
                     GetActionLabel="@(a => GetActionTemplate(a).Label)"
                     GetActionDescription="@(a => GetActionDescription(a))"
                     GetActionIcon="@(a => GetActionTemplate(a).Icon)"
                     OnAddTrigger="ShowTriggerSelection"
                     OnAddActionToTrigger="@(trigger => AddActionToTrigger(trigger))"
                     OnActionClick="EditAction"
                     OnActionMenuClick="ShowActionMenu">
    <EmptyTemplate>
        <h3>Build your workflow</h3>
        <p>Start with a trigger, then add actions.</p>
        <div class="workflow-builder-actions">
            <button class="btn-add-trigger" @onclick="ShowTriggerSelection">
                <i class="fe fe-zap"></i> + Add a trigger
            </button>
        </div>
    </EmptyTemplate>
    <AdditionalContent>
        @if (workflowDefinition.RouteRules.Any())
        {
            <div class="workflow-rules-section">
                <h4>Route Rules</h4>
                @foreach (var rule in workflowDefinition.RouteRules)
                {
                    <div class="workflow-rule-card route-rule">
                        <div class="rule-card-content">
                            <strong>When</strong> @rule.When<br />
                            <strong>Skip to stage</strong> @rule.GoToStage
                        </div>
                    </div>
                }
            </div>
        }
    </AdditionalContent>
</HiggsWorkflowBuilder>

@code {
    // Extended trigger class
    public class WorkflowTriggerWithActions
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = "fe-zap";
        public List<WorkflowAction> Actions { get; set; } = new();
        public bool IsExpanded { get; set; } = true;
    }

    private WorkflowDefinition workflowDefinition = new();
    private List<WorkflowTriggerWithActions> workflowTriggers = new();
    private List<WorkflowActionTemplate> actionTemplates = new();

    protected override void OnInitialized()
    {
        InitializeActionTemplates();
        LoadWorkflow();
    }

    private void InitializeActionTemplates()
    {
        actionTemplates = new()
        {
            new() { ActionType = "callApi", Label = "Call API", Icon = "fe-database" },
            new() { ActionType = "setValue", Label = "Set Value", Icon = "fe-edit-2" },
            new() { ActionType = "showMessage", Label = "Show Message", Icon = "fe-message-circle" },
            new() { ActionType = "validatePage", Label = "Validate Page", Icon = "fe-check-circle" },
            new() { ActionType = "Save", Label = "Save", Icon = "fe-save" }
        };
    }

    private void LoadWorkflow()
    {
        // Load workflow from API or database
        // Convert WorkflowDefinition.Events to WorkflowTriggerWithActions
        foreach (var evt in workflowDefinition.Events)
        {
            var trigger = new WorkflowTriggerWithActions
            {
                Type = evt.Key,
                Name = evt.Key,
                Actions = evt.Value
            };
            workflowTriggers.Add(trigger);
        }
    }

    private WorkflowActionTemplate GetActionTemplate(WorkflowAction action)
    {
        return actionTemplates.FirstOrDefault(t => t.ActionType == action.ActionType)
            ?? new() { Label = action.ActionType, Icon = "fe-square" };
    }

    private string GetActionDescription(WorkflowAction action)
    {
        return action.ActionType switch
        {
            "callApi" => $"{action.Parameters.GetValueOrDefault("method", "GET")} {action.Parameters.GetValueOrDefault("url", "")}",
            "setValue" => $"{action.Parameters.GetValueOrDefault("target", "")} = {action.Parameters.GetValueOrDefault("value", "")}",
            _ => GetActionTemplate(action).Description
        };
    }

    private void ShowTriggerSelection() { }
    private void AddActionToTrigger(WorkflowTriggerWithActions trigger) { }
    private void EditAction(WorkflowAction action) { }
    private void ShowActionMenu(WorkflowAction action) { }
}
```

### Custom Action Template

```razor
<HiggsWorkflowBuilder TTrigger="MyTrigger" TAction="MyAction"
                     WorkflowTriggers="@triggers"
                     GetTriggerActions="@(t => t.Actions)"
                     GetTriggerName="@(t => t.Name)"
                     GetActionLabel="@(a => a.Label)">
    <ActionTemplate Context="action">
        <div class="custom-action-card">
            <div class="action-badge @GetActionBadgeClass(action)">
                @action.Type
            </div>
            <div class="action-details">
                <strong>@action.Label</strong>
                <div class="action-params">
                    @foreach (var param in action.Parameters)
                    {
                        <span class="param-chip">@param.Key: @param.Value</span>
                    }
                </div>
            </div>
        </div>
    </ActionTemplate>
</HiggsWorkflowBuilder>
```

## Styling & Customization

### CSS Variables

The component uses CSS variables for easy theming:

```css
:root {
    --workflow-bg-primary: #ffffff;
    --workflow-bg-secondary: #f9fafb;
    --workflow-border-color: #e5e7eb;
    --workflow-text-primary: #1f2937;
    --workflow-text-secondary: #6b7280;
    --workflow-accent-color: #3b82f6;
    --workflow-success-color: #10b981;
}
```

### Custom Styles

Override default styles:

```css
.higgs-workflow-builder {
    /* Your custom styles */
}

.workflow-event-card {
    border: 2px solid #3b82f6;
    box-shadow: 0 4px 12px rgba(59, 130, 246, 0.1);
}

.event-card-icon {
    background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
}
```

## Integration with HierarchyBuilderPage

To replace the existing workflow UI in `HierarchyBuilderPage.razor`:

```razor
@if (ShowWorkflowPanel && WorkflowContext != null)
{
    <div class="workflow-builder-inline">
        <div class="workflow-inline-header">
            <!-- Header content -->
        </div>

        <div class="workflow-inline-body">
            <HiggsWorkflowBuilder TTrigger="WorkflowTrigger"
                                 TAction="WorkflowAction"
                                 WorkflowTriggers="@WorkflowTriggers"
                                 GetTriggerActions="@(t => t.Actions)"
                                 GetTriggerName="@(t => t.Name)"
                                 GetTriggerDescription="@(t => t.Description)"
                                 GetTriggerIcon="@(t => t.Icon)"
                                 GetActionLabel="@(a => GetWorkflowActionTemplate(a.ActionType).Label)"
                                 GetActionDescription="@GetWorkflowActionDescription"
                                 GetActionIcon="@(a => GetWorkflowActionTemplate(a.ActionType).Icon)"
                                 OnAddTrigger="ShowWorkflowTriggerSelection"
                                 OnAddActionToTrigger="SelectTriggerAndAddWorkflowAction"
                                 OnActionClick="EditWorkflowAction"
                                 OnActionMenuClick="EditWorkflowAction">
                <AdditionalContent>
                    @if (WorkflowDefinition.RouteRules.Any() || WorkflowDefinition.AssignmentRules.Any())
                    {
                        <div class="workflow-rules-section">
                            <!-- Rules rendering -->
                        </div>
                    }
                </AdditionalContent>
            </HiggsWorkflowBuilder>
        </div>
    </div>
}
```

## Best Practices

1. **Type Safety**: Use strongly-typed models for triggers and actions
2. **Performance**: Keep `GetTriggerActions` function lightweight
3. **Icons**: Use Feather Icons (fe-*) for consistency
4. **Empty State**: Provide a meaningful empty template with call-to-action
5. **Events**: Handle all events to provide full functionality
6. **Accessibility**: Ensure keyboard navigation works properly

## Examples

See `HiggsWorkflowBuilderExample.razor` for a complete working example.

## Browser Support

- Chrome/Edge (latest)
- Firefox (latest)
- Safari (latest)
- Mobile browsers (iOS Safari, Chrome Mobile)

## License

Part of the Higgs.Blazor component library.

## Related Components

- `HiggsInspectorPanel` - For editing action properties
- `HiggsBuilderLayout` - Overall builder layout
- `HiggsContextMenu` - Context menus for actions/triggers
- `HiggsHierarchyBuilder` - For hierarchy visualization

## Migration from Embedded Implementation

If you're migrating from the embedded workflow UI in `HierarchyBuilderPage.razor`:

1. Replace the workflow rendering section with `HiggsWorkflowBuilder`
2. Map your existing trigger/action models to the component parameters
3. Move workflow CSS to component-specific stylesheet
4. Update event handlers to use component events
5. Test all workflow operations thoroughly

## Support

For issues or questions, please contact the Higgs.Blazor team or refer to the component documentation.
