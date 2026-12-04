# Higgs.Blazor Builder Components - Quick Start

## Installation

### 1. Add Project Reference
```xml
<ItemGroup>
    <ProjectReference Include="..\..\Higgs.Blazor.Library\Higgs.Blazor\Higgs.Blazor.csproj" />
</ItemGroup>
```

### 2. Add Namespaces to _Imports.razor
```razor
@using Higgs.Blazor.Components.Builder
@using Higgs.Blazor.Models
@using Higgs.Blazor.Enums
```

---

## HiggsHierarchyBuilder

### Implement IHierarchyNode Interface

```csharp
public class MyNode : IHierarchyNode
{
    public string Id { get; set; }
    public string Title { get; set; }
    public string? Description { get; set; }
    public string? IconClass { get; set; }
    public IEnumerable<IHierarchyNode>? Children { get; set; }
}
```

### Basic Usage

```razor
@page "/hierarchy"

<HiggsHierarchyBuilder TNode="MyNode"
                       Data="@rootNode"
                       Layout="HierarchyLayout.Hybrid">
    <NodeTemplate Context="node">
        <div class="workflow-node-header">
            <div class="workflow-node-icon">
                <i class="@node.IconClass"></i>
            </div>
            <div class="workflow-node-content">
                <div class="workflow-node-title">@node.Title</div>
                <div class="workflow-node-description">@node.Description</div>
            </div>
        </div>
    </NodeTemplate>
</HiggsHierarchyBuilder>

@code {
    private MyNode? rootNode;

    protected override void OnInitialized()
    {
        rootNode = new MyNode
        {
            Id = "1",
            Title = "Root",
            IconClass = "fe fe-folder",
            Children = new List<IHierarchyNode>
            {
                new MyNode { Id = "2", Title = "Child 1", IconClass = "fe fe-file" },
                new MyNode { Id = "3", Title = "Child 2", IconClass = "fe fe-file" }
            }
        };
    }
}
```

### With Events

```razor
<HiggsHierarchyBuilder TNode="MyNode"
                       Data="@rootNode"
                       Layout="@layoutMode"
                       ExpandedNodes="@expandedNodes"
                       SelectedNodeId="@selectedNodeId"
                       OnNodeClick="HandleNodeClick"
                       OnNodeToggle="HandleNodeToggle"
                       OnNodeContextMenu="HandleContextMenu">
    <NodeTemplate Context="node">
        <!-- Node rendering -->
    </NodeTemplate>
</HiggsHierarchyBuilder>

@code {
    private HierarchyLayout layoutMode = HierarchyLayout.Hybrid;
    private HashSet<string> expandedNodes = new();
    private string? selectedNodeId;

    private async Task HandleNodeClick(MyNode node)
    {
        selectedNodeId = node.Id;
        StateHasChanged();
    }

    private async Task HandleNodeToggle(MyNode node)
    {
        // Handle expand/collapse
    }

    private async Task HandleContextMenu((MyNode node, MouseEventArgs args) data)
    {
        // Show context menu
    }
}
```

### Programmatic Control

```razor
@ref hierarchyBuilder

@code {
    private HiggsHierarchyBuilder<MyNode>? hierarchyBuilder;

    private void ExpandAll()
    {
        hierarchyBuilder?.ExpandAll();
    }

    private void CollapseAll()
    {
        hierarchyBuilder?.CollapseAll();
    }
}
```

---

## HiggsInspectorPanel

### Basic Usage

```razor
<HiggsInspectorPanel SelectedItem="@selectedItem">
    <PropertiesTemplate Context="item">
        <div class="inspector-section">
            <h4 class="inspector-section-title">Properties</h4>
            <div class="inspector-properties">
                <div class="property-row">
                    <label class="property-label">Name</label>
                    <input type="text" class="property-input" value="@item.Name" />
                </div>
            </div>
        </div>
    </PropertiesTemplate>
</HiggsInspectorPanel>

@code {
    private object? selectedItem;
}
```

### With Pin/Collapse

```razor
<HiggsInspectorPanel IsCollapsed="@isCollapsed"
                     IsPinned="@isPinned"
                     SelectedItem="@selectedItem"
                     OnPinnedChanged="HandlePinChanged"
                     OnCollapsedChanged="HandleCollapseChanged">
    <PropertiesTemplate Context="item">
        <!-- Properties UI -->
    </PropertiesTemplate>
</HiggsInspectorPanel>

@code {
    private bool isCollapsed = false;
    private bool isPinned = true;
    private object? selectedItem;

    private async Task HandlePinChanged(bool pinned)
    {
        isPinned = pinned;
        StateHasChanged();
    }

    private async Task HandleCollapseChanged(bool collapsed)
    {
        isCollapsed = collapsed;
        StateHasChanged();
    }
}
```

### With Multiple Tabs

```razor
<HiggsInspectorPanel Tabs="@tabs"
                     SubTabs="@subTabs"
                     ActiveTab="@activeTab"
                     SelectedItem="@selectedItem"
                     OnTabChanged="HandleTabChanged">
    <ContentTemplate>
        @switch (activeTab)
        {
            case "Inspector":
                <!-- Inspector content -->
                break;
            case "Events":
                <!-- Events content -->
                break;
            case "Config":
                <!-- Config content -->
                break;
        }
    </ContentTemplate>
</HiggsInspectorPanel>

@code {
    private List<string> tabs = new() { "Inspector", "Events", "Config" };
    private List<string> subTabs = new() { "General", "Advanced" };
    private string activeTab = "Inspector";

    private async Task HandleTabChanged(string tab)
    {
        activeTab = tab;
        StateHasChanged();
    }
}
```

---

## Complete Example: Hierarchy with Inspector

```razor
@page "/builder"
@using YourNamespace.Models

<div class="builder-container">
    <main class="builder-main">
        <HiggsHierarchyBuilder TNode="MyNode"
                               Data="@rootNode"
                               Layout="HierarchyLayout.Hybrid"
                               ExpandedNodes="@expandedNodes"
                               SelectedNodeId="@selectedNodeId"
                               OnNodeClick="HandleNodeClick">
            <NodeTemplate Context="node">
                <div class="workflow-node-header">
                    <div class="workflow-node-icon">
                        <i class="@node.IconClass"></i>
                    </div>
                    <div class="workflow-node-content">
                        <div class="workflow-node-title">@node.Title</div>
                        <div class="workflow-node-description">@node.Description</div>
                    </div>
                </div>
            </NodeTemplate>
        </HiggsHierarchyBuilder>
    </main>

    <HiggsInspectorPanel IsCollapsed="@isInspectorCollapsed"
                         IsPinned="@isInspectorPinned"
                         SelectedItem="@selectedNode"
                         OnPinnedChanged="HandleInspectorPinChanged">
        <PropertiesTemplate Context="item">
            <div class="inspector-section">
                <h4 class="inspector-section-title">Node Properties</h4>
                <div class="inspector-properties">
                    <div class="property-row">
                        <label class="property-label">Title</label>
                        <input type="text" class="property-input" 
                               value="@((item as MyNode)?.Title)" />
                    </div>
                    <div class="property-row">
                        <label class="property-label">Description</label>
                        <input type="text" class="property-input" 
                               value="@((item as MyNode)?.Description)" />
                    </div>
                </div>
            </div>
        </PropertiesTemplate>
    </HiggsInspectorPanel>
</div>

@code {
    private MyNode? rootNode;
    private HashSet<string> expandedNodes = new();
    private string? selectedNodeId;
    private MyNode? selectedNode;
    private bool isInspectorCollapsed = true;
    private bool isInspectorPinned = false;

    protected override void OnInitialized()
    {
        rootNode = new MyNode
        {
            Id = "1",
            Title = "Root Node",
            Description = "Top level",
            IconClass = "fe fe-folder",
            Children = new List<IHierarchyNode>
            {
                new MyNode 
                { 
                    Id = "2", 
                    Title = "Child 1", 
                    Description = "First child",
                    IconClass = "fe fe-file" 
                },
                new MyNode 
                { 
                    Id = "3", 
                    Title = "Child 2", 
                    Description = "Second child",
                    IconClass = "fe fe-file" 
                }
            }
        };
    }

    private async Task HandleNodeClick(MyNode node)
    {
        selectedNodeId = node.Id;
        selectedNode = node;
        
        // Auto-expand inspector if not pinned
        if (!isInspectorPinned)
        {
            isInspectorCollapsed = false;
        }
        
        StateHasChanged();
    }

    private async Task HandleInspectorPinChanged(bool pinned)
    {
        isInspectorPinned = pinned;
        
        // Auto-collapse if unpinned and no selection
        if (!pinned && selectedNode == null)
        {
            isInspectorCollapsed = true;
        }
        
        StateHasChanged();
    }
}
```

---

## Adapter Pattern for Existing Models

If you have existing data models, create adapter classes:

```csharp
public class ExistingModel
{
    public string Id { get; set; }
    public string Name { get; set; }
    public List<ExistingModel>? SubItems { get; set; }
}

// Adapter
public class ExistingModelNode : IHierarchyNode
{
    private readonly ExistingModel _model;

    public ExistingModelNode(ExistingModel model)
    {
        _model = model;
    }

    public string Id => _model.Id;
    public string Title => _model.Name;
    public string? Description => $"Has {_model.SubItems?.Count ?? 0} children";
    public string? IconClass => "fe fe-box";
    
    public IEnumerable<IHierarchyNode>? Children => 
        _model.SubItems?.Select(s => new ExistingModelNode(s));

    // Access original model
    public ExistingModel Model => _model;
}
```

Then use in component:
```razor
<HiggsHierarchyBuilder TNode="ExistingModelNode"
                       Data="@(existingData != null ? new ExistingModelNode(existingData) : null)">
    <!-- ... -->
</HiggsHierarchyBuilder>
```

---

## CSS Classes

The components use these CSS classes (define in your theme):

### HiggsHierarchyBuilder
- `.higgs-hierarchy-builder` - Root container
- `.hierarchy-container` - Inner container
- `.hierarchy-canvas`, `.workflow-canvas` - Canvas area
- `.hierarchy-root`, `.workflow-root` - Root node container
- `.node-container`, `.workflow-node-container` - Node wrapper
- `.workflow-node` - Individual node
- `.workflow-node.selected` - Selected node
- `.workflow-expand-btn` - Expand/collapse button
- `.node-children`, `.workflow-children` - Children container
- `.workflow-children.horizontal` - Horizontal layout
- `.workflow-children.vertical` - Vertical layout
- `.workflow-connector-line` - Connector lines

### HiggsInspectorPanel
- `.higgs-inspector-panel` - Root container
- `.higgs-inspector-panel.collapsed` - Collapsed state
- `.higgs-inspector-panel.pinned` - Pinned state
- `.inspector-header` - Header section
- `.inspector-tabs` - Tab container
- `.tab-btn`, `.tab-btn.active` - Tab buttons
- `.inspector-sub-tabs` - Sub-tab container
- `.sub-tab-btn`, `.sub-tab-btn.active` - Sub-tab buttons
- `.inspector-content` - Content area
- `.inspector-empty` - Empty state
- `.inspector-section` - Section container
- `.inspector-properties` - Properties container
- `.property-row` - Property row
- `.property-label` - Property label
- `.property-input` - Property input

---

## Next Steps

1. Include CSS files in your app:
   ```html
   <link href="_content/Higgs.Blazor.Theme/css/components/hierarchy-builder.css" rel="stylesheet" />
   <link href="_content/Higgs.Blazor.Theme/css/components/inspector-panel.css" rel="stylesheet" />
   ```

2. See **EXTRACTION_SUMMARY.md** for complete API reference

3. Check **ARCHITECTURE_GUIDE.md** for overall architecture
