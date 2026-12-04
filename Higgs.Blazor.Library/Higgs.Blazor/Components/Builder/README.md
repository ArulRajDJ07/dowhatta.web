# Higgs.Blazor Builder Components

This folder contains components related to building and designing hierarchical structures and workflows.

## Components

### ? Core Builder Components (5 Total)

#### 1. **HiggsBuilderLayout.razor** - Main layout structure
- Provides the overall page layout for builder pages
- Contains slots for explorer, header, toolbar, main content, and inspector
- Manages panel visibility
- **NEW** - Phase 2

#### 2. **HiggsProductExplorer.razor** - Generic item explorer
- Generic component with `TProduct` type parameter
- Item list with selection and context menus
- Pin/collapse functionality
- Custom item and context menu templates
- Empty state handling
- **NEW** - Phase 2

#### 3. **HiggsBuilderToolbar.razor** - Toolbar with left/right areas
- Simple two-column toolbar layout
- Flexible content via RenderFragments
- **NEW** - Phase 2

#### 4. **HiggsHierarchyBuilder.razor** - Generic hierarchy visualization
- Supports Vertical, Horizontal, and Hybrid layouts
- Generic `TNode : IHierarchyNode` for any data type
- Expand/collapse, selection, context menus
- Custom node rendering via templates
- **Existing** - Phase 1

#### 5. **HiggsInspectorPanel.razor** - Property inspector with tabs
- Collapsible/expandable with pin support
- Multiple tabs and sub-tabs
- Custom templates for content
- Visual Studio-style behavior
- **Existing** - Phase 1

## Usage

These components work together to create full-featured builder pages.

### Complete Builder Page Example
```razor
<HiggsBuilderLayout IsExplorerCollapsed="@isCollapsed">
    <ExplorerContent>
        <HiggsProductExplorer TProduct="Product"
                              Items="@products"
                              SelectedItem="@selected"
                              GetItemId="@(p => p.Id)"
                              OnItemClick="HandleSelect" />
    </ExplorerContent>
    
    <GlobalHeaderContent>
        <!-- Header with title and actions -->
    </GlobalHeaderContent>
    
    <ToolbarContent>
        <HiggsBuilderToolbar>
            <LeftContent><!-- Buttons --></LeftContent>
            <RightContent><!-- Settings --></RightContent>
        </HiggsBuilderToolbar>
    </ToolbarContent>
    
    <MainContent>
        <HiggsHierarchyBuilder TNode="MyNode"
                               Data="@rootNode"
                               Layout="HierarchyLayout.Hybrid"
                               OnNodeClick="HandleClick" />
    </MainContent>
    
    <InspectorContent>
        <HiggsInspectorPanel SelectedItem="@selectedNode">
            <PropertiesTemplate>
                <!-- Property editing UI -->
            </PropertiesTemplate>
        </HiggsInspectorPanel>
    </InspectorContent>
</HiggsBuilderLayout>
```

## Implementation Details

### Phase 1: Core Components (Complete)
- Extracted HiggsHierarchyBuilder
- Extracted HiggsInspectorPanel
- Result: 39% code reduction (470 lines)

### Phase 2: Layout Components (Complete)
- Extracted HiggsBuilderLayout
- Extracted HiggsProductExplorer
- Extracted HiggsBuilderToolbar
- Result: Additional 32% code reduction (230 lines)

### Combined Result
- **Total Reduction:** 58% (700 lines)
- **Components Created:** 5 reusable components
- **Status:** ? Complete

## Documentation

See the following documents for complete information:

- **EXTRACTION_SUMMARY.md** - Phase 1 API documentation
- **QUICK_START.md** - Quick start guide
- **REFACTORING_COMPLETE.md** - Phase 2 summary
- **FINAL_SUMMARY.md** - Complete overview

## Architecture

```
HiggsBuilderLayout
??? HiggsProductExplorer<TProduct>
??? GlobalHeaderContent
??? ToolbarContent
?   ??? HiggsBuilderToolbar
??? MainContent
?   ??? HiggsHierarchyBuilder<TNode>
??? InspectorContent
    ??? HiggsInspectorPanel
```

## Status
? **Complete** - All builder components extracted and refactored  
? **Build:** Successful  
? **Ready for:** Runtime testing and reuse across products

## Reusability

These components can be used in all DoWhatta products:
- FieldNote product builder
- KonnetIN builder
- Joshbrains content builder
- Bewell health plan builder
- StoreWings store builder
- Apartments unit builder
- Plus 5 more products

**Result:** Consistent UI and behavior across all products with minimal code!
