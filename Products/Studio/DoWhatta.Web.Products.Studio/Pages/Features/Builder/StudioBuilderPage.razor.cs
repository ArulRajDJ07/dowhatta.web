using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Web.Products.Studio.Components.Features.Builder;
using DoWhatta.Web.Products.Studio.Models;
using DoWhatta.Web.Products.Studio.Services;
using DoWhatta.Web.Platform.Service.Workflow.Services;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.Web.Platform.Service.Models;
using DoWhatta.Web.Platform.Service.DesignChat;
using DoWhatta.Web.Platform.Service.Builder;
using Higgs.Blazor.Components.Builder;
using Higgs.Blazor.Components.Feedback;
using Higgs.Blazor.Enums;
using Higgs.Blazor.Models;
using Higgs.Blazor.Common;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DoWhatta.Web.Products.Studio.Pages.Features.Builder;

public partial class StudioBuilderPage : IDisposable
{
    #region Parameters and Dependencies

    [Parameter]
    public string page { get; set; }
    
    [Inject]
    private IWorkflowService WorkflowService { get; set; } = default!;
    
    [Inject]
    private IPageWorkflowService PageWorkflowService { get; set; } = default!;

    #endregion

    #region Component References

    private HiggsHierarchyBuilder<HierarchyProductNode>? hierarchyBuilder;
    private StudioWorkflowBuilder? workflowBuilder;
    private StudioFormBuilder? formBuilder;
    private StudioHierarchyBuilder? studioHierarchyBuilder;

    #endregion

    #region State Properties - Product & Hierarchy

    private List<HierarchyProduct> Products = new();
    private string? SelectedProductId;
    private HierarchyProduct? SelectedProduct => Products.FirstOrDefault(p => p.Id == SelectedProductId);
    private HierarchyLayout LayoutMode = HierarchyLayout.Hybrid;
    private HashSet<string> ExpandedNodes = new();
    private string? ActiveMenuNodeId;
    private SelectedNodeInfo? SelectedNode;
    
    private bool IsLoadingProductHierarchy = false;
    private string HierarchyLoadingMessage = "";
    private int HierarchyLoadingProgress = 0;

    #endregion

    #region State Properties - UI Panels

    private bool IsProductPanelCollapsed = false;
    private bool IsInspectorPanelCollapsed = true;
    private bool IsProductPanelPinned = true;
    private bool IsInspectorPanelPinned = false;
    private bool ShowLayoutMenu = false;
    private bool ShowHierarchyLevelMenu = false;
    private bool ShowBuilder = false;
    private bool IsInitialPageLoading = true;

    #endregion

    #region State Properties - Inspector & Tabs

    private string ActiveInspectorTab = "Properties";
    private string ActiveInspectorSubTab = "General";
    private List<string> InspectorTabs = new() { "Properties", "Events", "Config" };
    private List<string> InspectorSubTabs = new() { "General", "Events", "Config" };
    private List<PageSectionsResponceDTO> RenderedSections = new();

    #endregion

    #region State Properties - Node Editing

    private bool ShowEditDialog = false;
    private string DialogTitle = "";
    private string EditingName = "";
    private string EditingCode = "";
    private int EditingProductType = 0;
    private NodeType EditingNodeType;
    private string? EditingNodeId;
    private string? EditingParentId;
    
    private bool IsCreatingNewNode = false;
    private PendingNodeInfo? PendingNode;
    private string NewNodeName = "";
    private string NewNodeCode = "";
    private string NewNodeDescription = "";
    private string NewFieldType = "Text";

    #endregion

    #region State Properties - Hierarchy & View

    private int? ActiveHierarchyLevel = null;
    private string? SelectedNodeIdForHierarchy => SelectedNode?.Id;
    private bool _hasRendered = false;

    #endregion

    #region State Properties - Workflow Builder

    private bool ShowWorkflowPanel = false;

    #region Design by AI

    private bool ShowDesignChat;
    /// <summary>The changes the assistant is proposing now. Shown as cards on the canvas in the next step.</summary>
    private DesignChatProposal? DesignProposal;
    private string? SelectedPendingRef;
    private int DesignSavedCount;
    private DesignProposalMapper.Result? DesignView =>
        SelectedProduct == null ? null : DesignProposalMapper.Apply(SelectedProduct, DesignProposal);
    /// <summary>The product the canvas draws: the saved product, plus the proposed cards while a proposal is open.</summary>
    private HierarchyProduct? DisplayProduct => DesignProposal == null ? SelectedProduct : DesignView?.Product;
    private DesignChatItem? SelectedPendingItem =>
        SelectedPendingRef == null ? null : DesignProposal?.Items.FirstOrDefault(i => i.Ref == SelectedPendingRef);

    /// <summary>The simple values in a proposed item's payload (text, numbers, true or false), shown as inputs.</summary>
    private static List<KeyValuePair<string, string>> PendingPayloadFields(DesignChatItem item)
    {
        var list = new List<KeyValuePair<string, string>>();
        if (item.Payload is { ValueKind: System.Text.Json.JsonValueKind.Object } p)
            foreach (var prop in p.EnumerateObject())
                if (prop.Value.ValueKind is System.Text.Json.JsonValueKind.String or System.Text.Json.JsonValueKind.Number
                    or System.Text.Json.JsonValueKind.True or System.Text.Json.JsonValueKind.False)
                    list.Add(new(prop.Name, prop.Value.ToString()));
        return list;
    }

    /// <summary>Renames a proposed item: the card name, and every payload text that carried the old name.</summary>
    private static void SetPendingName(DesignChatItem item, string name)
    {
        var old = item.DisplayName;
        item.DisplayName = name;
        if (item.Payload is not { ValueKind: System.Text.Json.JsonValueKind.Object } p) return;
        var node = System.Text.Json.Nodes.JsonNode.Parse(p.GetRawText()) as System.Text.Json.Nodes.JsonObject;
        if (node == null) return;
        foreach (var kv in node.ToList())
            if (kv.Value is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var str) && str == old)
                node[kv.Key] = name;
        item.Payload = System.Text.Json.JsonSerializer.SerializeToElement(node);
    }

    /// <summary>Edits one payload value, keeping its type (number, true or false, or text).</summary>
    private static void SetPendingPayload(DesignChatItem item, string key, string value)
    {
        if (item.Payload is not { ValueKind: System.Text.Json.JsonValueKind.Object } p) return;
        var node = System.Text.Json.Nodes.JsonNode.Parse(p.GetRawText()) as System.Text.Json.Nodes.JsonObject;
        if (node == null || !node.ContainsKey(key)) return;
        var kind = p.GetProperty(key).ValueKind;
        node[key] = kind switch
        {
            System.Text.Json.JsonValueKind.Number when decimal.TryParse(value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var n) => n,
            System.Text.Json.JsonValueKind.True or System.Text.Json.JsonValueKind.False when bool.TryParse(value, out var b) => b,
            _ => value
        };
        item.Payload = System.Text.Json.JsonSerializer.SerializeToElement(node);
    }

    private void ExpandPending()
    {
        if (DisplayProduct != null) ExpandToShowPending(new HierarchyProductNode(DisplayProduct));
    }

    private void RemoveSelectedPending()
    {
        if (DesignProposal != null && SelectedPendingRef != null)
            DesignProposal = DesignProposalMapper.Without(DesignProposal, SelectedPendingRef);
        SelectedPendingRef = null;
        if (DesignProposal is { Items.Count: 0 }) DesignProposal = null;
    }

    private int DesignChatProductId => int.TryParse(SelectedProduct?.Id, out var id) ? id : 0;

    private void ToggleDesignChat()
    {
        ShowDesignChat = !ShowDesignChat;
        if (!ShowDesignChat) { DesignProposal = null; SelectedPendingRef = null; DesignSavedCount = 0; }
    }

    private async Task HandleDesignAccepted(DesignChatAccepted accepted)
    {
        DesignProposal = null;
        SelectedPendingRef = null;
        DesignSavedCount = accepted.CreatedIds.Count;
        if (SelectedProduct != null)
        {
            await LoadProductHierarchy(SelectedProduct);
            ExpandedNodes.Add(CreatePrefixedId(NodeType.Product, SelectedProduct.Name, SelectedProduct.Id));
        }
        ShowToast("Saved to the draft. Use Publish when you are ready.", HiggsToastType.Success);
        StateHasChanged();
    }

    private void HandleDesignProposal(DesignChatProposal? proposal)
    {
        DesignProposal = proposal;
        if (proposal != null) DesignSavedCount = 0;
        SelectedPendingRef = null;
        if (proposal != null && DisplayProduct != null) ExpandToShowPending(new HierarchyProductNode(DisplayProduct));
        StateHasChanged();
    }

    /// <summary>Opens every node that has a proposed card below it, so the new cards are visible.</summary>
    private bool ExpandToShowPending(IHierarchyNode node)
    {
        var any = node.IsPending;
        foreach (var child in node.Children ?? Enumerable.Empty<IHierarchyNode>())
            any |= ExpandToShowPending(child);
        if (any) ExpandedNodes.Add(node.Id);
        return any;
    }

    #endregion
    private WorkflowNodeContext? WorkflowContext;
    private WorkflowDefinition WorkflowDefinition = new();
    private List<WorkflowTrigger> WorkflowTriggers = new();
    private WorkflowTrigger? SelectedWorkflowTrigger;
    private bool IsWorkflowJsonPanelCollapsed = true;
    private bool ShowWorkflowSaveSuccess = false;
    private string WorkflowSaveMessage = "";
    private HiggsToastType ToastType = HiggsToastType.Success;

    #endregion

    #region State Properties - Form Builder

    private bool ShowFormBuilderPanel = false;
    private FormBuilderNodeContext? FormBuilderContext;
    private FormPageDefinition? CurrentFormPage;
    private FormSectionDefinition? SelectedFormSection;
    private FormFieldDefinition? SelectedFormField;
    private bool ShowFormSectionPanel = false;
    private string ActiveFormSectionTab = "Add Section";
    private string FormSectionTabActive = "template";
    private string NewFormSectionName = "";
    private string NewFormSectionIcon = "fe-layers";
    private string NewFormSectionLayoutStyle = "Single";
    private List<FormFieldTemplate> FormFieldTemplates = new();
    private List<FormSectionTemplate> FormSectionTemplates = new();

    #endregion

    #region Template Data - Actions

    // Only actions something carries out (the shared workflow vocabulary).
    private List<ActionTemplate> ActionTemplates = WorkflowCatalog.Actions();

    #endregion

    #region Lifecycle Methods

    protected override void OnInitialized()
    {
        ShowBuilder = true;
        Navigation.LocationChanged += OnLocationChanged;
    }

    private void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
    {
        StateHasChanged();
        UpdateBreadcrumb();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !_hasRendered)
        {
            _hasRendered = true;

            try
            {
                await LoadProductsFromAPI();
                await Task.Delay(300);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in OnAfterRenderAsync: {ex.Message}");
                await Task.Delay(500);
            }
            finally
            {
                UpdateBreadcrumb();
                IsInitialPageLoading = false;
                StateHasChanged();
            }
        }
    }

    public void Dispose()
    {
        LayoutManager.ClearBreadcrumb();
        Navigation.LocationChanged -= OnLocationChanged;
    }

    #endregion

    #region Data Loading - Products

    private async Task LoadProductsFromAPI()
    {
        try
        {
            Console.WriteLine("Starting LoadProductsFromAPI...");
            await Task.Delay(100);

            var apiProducts = await LicenseService.GetAllProductbyOrganization(1);
            Console.WriteLine($"API returned {apiProducts?.Count ?? 0} products");

            await Task.Delay(100);

            if (apiProducts != null && apiProducts.Any())
            {
                var totalProducts = apiProducts.Count;
                var loadedProducts = 0;
                var productsList = new List<HierarchyProduct>();

                foreach (var product in apiProducts)
                {
                    try
                    {
                        Console.WriteLine($"Loading product: {product.Name} (ID: {product.Id})");
                        
                        var hierarchyProduct = new HierarchyProduct
                        {
                            Id = product.Id.ToString(),
                            Name = product.Name,
                            Code = product.Code ?? string.Empty,
                            ProductType = 0,
                            WorkflowConfigJson = product.WorkflowJson,
                            Features = new List<HierarchyFeature>()
                        };

                        productsList.Add(hierarchyProduct);

                        loadedProducts++;

                        await Task.Delay(50);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error loading product {product.Id}: {ex.Message}");
                        loadedProducts++;
                    }
                }

                Products = productsList;
                Console.WriteLine($"Products list now has {Products.Count} items");

                LayoutManager.UpdateLoadingProgress("Products loaded successfully!", 100);

                await Task.Delay(200);
            }
            else
            {
                Console.WriteLine("No products returned from API or list is null/empty");
                Products = new List<HierarchyProduct>();

                LayoutManager.UpdateLoadingProgress("No products found", 100);

                await Task.Delay(200);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading products: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            Products = new List<HierarchyProduct>();

            LayoutManager.UpdateLoadingProgress("Error loading products", 100);

            await Task.Delay(500);
        }
    }

   private async Task<HierarchyFeature> MapFeatureToHierarchy(ProductFeatureResponse featureResponse)
    {
        var hierarchyFeature = new HierarchyFeature
        {
            Id = featureResponse.Id.ToString(),
            ProductId = featureResponse.ProductId.ToString(),
            FeatureName = featureResponse.FeatureName ?? string.Empty,
            FeatureCode = featureResponse.FeatureCode ?? string.Empty,
            FeatureOrder = featureResponse.FeatureOrder,
            WorkflowConfigJson = featureResponse.WorkflowJson,
            Pages = new List<HierarchyPage>()
        };

        try
        {
            var apiPages = await LicenseService.GetAllPagebyFeature(featureResponse.Id);

            if (apiPages != null && apiPages.Any())
            {
                var pagesList = new List<HierarchyPage>();
                foreach (var page in apiPages.OrderBy(p => p.DisplayOrder))
                {
                    try
                    {
                        var hierarchyPage = await MapPageToHierarchy(page);
                        pagesList.Add(hierarchyPage);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error loading page {page.Id}: {ex.Message}");
                    }
                }
                hierarchyFeature.Pages = pagesList;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading pages for feature {featureResponse.Id}: {ex.Message}");
        }

        return hierarchyFeature;
    }

    private async Task<HierarchyPage> MapPageToHierarchy(FeaturePageResponse pageResponse)
    {
        var hierarchyPage = new HierarchyPage
        {
            Id = pageResponse.Id.ToString(),
            FeatureId = pageResponse.ProductFeatureId.ToString(),
            PageTitle = pageResponse.PageTitle ?? string.Empty,
            DisplayOrder = pageResponse.DisplayOrder,
            WorkflowConfigJson = pageResponse.WorkflowJson,
            Sections = new List<HierarchySection>()
        };

        try
        {
            var apiSections = await LicenseService.GetAllSectionbyPage(pageResponse.Id);

            if (apiSections != null && apiSections.Any())
            {
                var sectionsList = new List<HierarchySection>();
                foreach (var section in apiSections.OrderBy(s => s.DisplayOrder))
                {
                    try
                    {
                        var hierarchySection = MapSectionToHierarchy(section);
                        sectionsList.Add(hierarchySection);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error loading section {section.Id}: {ex.Message}");
                    }
                }
                hierarchyPage.Sections = sectionsList;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading sections for page {pageResponse.Id}: {ex.Message}");
        }

        return hierarchyPage;
    }

    private HierarchySection MapSectionToHierarchy(PageSectionResponse sectionResponse)
    {
        var hierarchySection = new HierarchySection
        {
            Id = sectionResponse.Id.ToString(),
            PageId = sectionResponse.FeaturePageId.ToString(),
            PageTitle = sectionResponse.PageTitle ?? string.Empty,
            DisplayOrder = sectionResponse.DisplayOrder,
            WorkflowConfigJson = sectionResponse.WorkflowJson,
            Fields = new List<HierarchyField>()
        };

        if (sectionResponse.Fields != null && sectionResponse.Fields.Any())
        {
            hierarchySection.Fields = sectionResponse.Fields
                .OrderBy(f => f.DisplayOrder ?? 0)
                .Select(field => MapFieldToHierarchy(field))
                .ToList();
        }

        return hierarchySection;
    }

    private HierarchyField MapFieldToHierarchy(PageFieldResponse fieldResponse)
    {
        return new HierarchyField
        {
            Id = fieldResponse.Id.ToString(),
            PageSectionId = fieldResponse.PageSectionId.ToString(),
            FieldName = fieldResponse.FieldName ?? string.Empty,
            FieldType = fieldResponse.FieldType.ToString(),
            DisplayOrder = fieldResponse.DisplayOrder ?? 0
        };
    }

    private string GetNodeTypeName(NodeType type)
    {
        return type switch
        {
            NodeType.Product => "Product",
            NodeType.Feature => "Feature",
            NodeType.Page => "Page",
            NodeType.Section => "Section",
            NodeType.Field => "Field",
            _ => "Item"
        };
    }

    private string GetNodeTypeIcon(NodeType type)
    {
        return type switch
        {
            NodeType.Product => "fe-package",
            NodeType.Feature => "fe-grid",
            NodeType.Page => "fe-file-text",
            NodeType.Section => "fe-layers",
            NodeType.Field => "fe-edit-3",
            _ => "fe-circle"
        };
    }

    private NodeType GetNodeType(IHierarchyNode node)
    {
        return node switch
        {
            HierarchyProductNode => NodeType.Product,
            HierarchyFeatureNode => NodeType.Feature,
            HierarchyPageNode => NodeType.Page,
            HierarchySectionNode => NodeType.Section,
            HierarchyFieldNode => NodeType.Field,
            _ => NodeType.Product
        };
    }

    private string ExtractRawId(string prefixedId)
    {
        var parts = prefixedId.Split("__");
        return parts.Length >= 3 ? parts[2] : prefixedId;
    }

    private string CreatePrefixedId(NodeType nodeType, string name, string rawId)
    {
        return $"{nodeType}__{name}__{rawId}";
    }

    #endregion

    #region Product Management

    private async Task SelectProduct(HierarchyProduct product)
    {
        SelectedProductId = product.Id;
        SelectedNode = null;

        ExpandedNodes.Clear();
        ActiveMenuNodeId = null;

        if (!IsInspectorPanelPinned)
        {
            IsInspectorPanelCollapsed = true;
        }

        UpdateBreadcrumb();

        if (product.Features == null || !product.Features.Any())
        {
            await LoadProductHierarchy(product);
        }

        // Open the product itself so its features show, then the first feature.
        ExpandedNodes.Add(CreatePrefixedId(NodeType.Product, product.Name, product.Id));
        StateHasChanged();

        if (product.Features?.Any() == true)
        {
            var firstFeature = product.Features.OrderBy(f => f.FeatureOrder).First();
            ExpandedNodes.Add(CreatePrefixedId(NodeType.Feature, firstFeature.FeatureName, firstFeature.Id));
        }
    }

    private async Task LoadProductHierarchy(HierarchyProduct product)
    {
        IsLoadingProductHierarchy = true;
        HierarchyLoadingProgress = 0;
        HierarchyLoadingMessage = "Loading product structure...";

        UpdateBreadcrumb();
        StateHasChanged();
        await Task.Yield();

        try
        {
            HierarchyLoadingProgress = 20;
            HierarchyLoadingMessage = "Fetching features...";
            StateHasChanged();
            await Task.Yield();

            var apiFeatures = await LicenseService.GetAllFeaturebyProduct(int.Parse(product.Id));

            HierarchyLoadingProgress = 50;
            HierarchyLoadingMessage = "Loading features and pages...";
            StateHasChanged();
            await Task.Yield();

            if (apiFeatures != null && apiFeatures.Any())
            {
                var featureTasks = apiFeatures.Select(async feature => await MapFeatureToHierarchy(feature));
                product.Features = (await Task.WhenAll(featureTasks)).ToList();
            }
            else
            {
                product.Features = new List<HierarchyFeature>();
            }

            HierarchyLoadingProgress = 100;
            HierarchyLoadingMessage = "Hierarchy loaded!";
            StateHasChanged();

            await Task.Delay(300);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading hierarchy for product {product.Id}: {ex.Message}");
            product.Features = new List<HierarchyFeature>();
            HierarchyLoadingMessage = "Error loading hierarchy";
            HierarchyLoadingProgress = 100;
            StateHasChanged();
            await Task.Delay(500);
        }
        finally
        {
            IsLoadingProductHierarchy = false;
            HierarchyLoadingProgress = 0;
            HierarchyLoadingMessage = "";
            UpdateBreadcrumb();
            StateHasChanged();
        }
    }
    #endregion

    #region Node Management

    private void AddNewProduct()
    {
        EditingNodeId = null;
        EditingParentId = null;
        EditingNodeType = NodeType.Product;
        EditingName = "";
        EditingCode = "";
        EditingProductType = 0;
        NewProductShort = ""; NewProductRoute = ""; NewProductError = null;
        DialogTitle = "Add New Product";
        ShowEditDialog = true;
    }

    private void EditProduct(string productId)
    {
        var product = Products.FirstOrDefault(p => p.Id == productId);
        if (product != null)
        {
            EditNode(productId, product.Name, NodeType.Product);
        }
    }

    private async Task HandleAddChild(IHierarchyNode node)
    {
        if (node.IsPending)
        {
            ShowToast("This is only proposed. Accept the proposal first, then add to it.", HiggsToastType.Info);
            return;
        }
        var nodeType = GetNodeType(node);
        NodeType childType;
        switch (nodeType)
        {
            case NodeType.Product:
                childType = NodeType.Feature;
                break;
            case NodeType.Feature:
                childType = NodeType.Page;
                break;
            case NodeType.Page:
                childType = NodeType.Section;
                break;
            case NodeType.Section:
                childType = NodeType.Field;
                break;
            default:
                return;
        }

        IsCreatingNewNode = true;
        PendingNode = new PendingNodeInfo
        {
            ParentId = node.Id,
            Type = childType,
            ParentType = nodeType
        };

        NewNodeName = "";
        NewNodeCode = "";
        NewNodeDescription = "";
        NewFieldType = "Text";

        var rawParentId = ExtractRawId(node.Id);
        var tempNodeId = $"{childType}__New__{Guid.NewGuid()}";
        
        SelectedNode = new SelectedNodeInfo
        {
            Id = tempNodeId,
            Title = $"New {GetNodeTypeName(childType)}",
            Type = childType
        };

        var workflowJson = GetNodeWorkflowJson(rawParentId, nodeType);
        
        // Check workflow configuration for parent node before rendering
        bool isWorkflowValid = CheckWorkflowConfigurationForNode(workflowJson, childType);
        
        if (!isWorkflowValid)
        {
            // The parent has no OnLoad/OnRender workflow (a new product, for example), so the usual inspector form
            // cannot be drawn. Offer a small form with the standard fields instead of blocking.
            RenderedSections = new List<PageSectionsResponceDTO>();
            IsCreatingNewNode = false;
            PendingNode = null;
            SelectedNode = null;
            QuickAddParentId = rawParentId;
            QuickAddType = childType;
            QuickAddName = "";
            QuickAddText = "";
            QuickAddFieldType = 1;
            QuickAddRequired = false;
            QuickAddError = null;
            ShowQuickAdd = true;
            StateHasChanged();
            return;
        }
        
        try
        {
            Console.WriteLine($"HandleAddChild: Parent={nodeType}(ID:{rawParentId}), Child={childType}, Reading workflow from parent");
            Console.WriteLine($"HandleAddChild: WorkflowJson exists: {!string.IsNullOrEmpty(workflowJson)}");
            
            var renderedSections = await PageWorkflowService.RenderPageWorkflow(
                "0",
                childType.ToString(), 
                workflowJson,
                isCreationMode: true);

            if (renderedSections != null && renderedSections.Any())
            {
                RenderedSections = renderedSections;
                Console.WriteLine($"HandleAddChild: ✅ Loaded {renderedSections.Count} rendered sections from parent's workflow");
                Console.WriteLine($"HandleAddChild: Total fields: {renderedSections.Sum(s => s.Fields?.Count ?? 0)}");
                
                foreach (var section in renderedSections)
                {
                    Console.WriteLine($"  Section '{section.PageTitle}': {section.Fields?.Count ?? 0} fields");
                    if (section.Fields != null)
                    {
                        foreach (var field in section.Fields.Take(3))
                        {
                            Console.WriteLine($"    - {field.FieldName} ({field.FieldType}): Value='{field.Value}'");
                        }
                    }
                }
                
                // Open inspector panel only if we have rendered sections
                IsInspectorPanelCollapsed = false;
            }
            else
            {
                RenderedSections = new List<PageSectionsResponceDTO>();
                Console.WriteLine("HandleAddChild: ⚠️ No rendered sections returned, will use fallback fields");
                ShowToast($"No fields rendered for new {GetNodeTypeName(childType).ToLower()}. Check the parent's OnRender action configuration.", HiggsToastType.Warning);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"HandleAddChild: ❌ Error rendering workflow metadata - {ex.Message}");
            Console.WriteLine($"HandleAddChild: Stack trace: {ex.StackTrace}");
            RenderedSections = new List<PageSectionsResponceDTO>();
            ShowToast($"Error rendering workflow: {ex.Message}", HiggsToastType.Error);
        }
        
        Console.WriteLine($"HandleAddChild: State before update - IsCreatingNewNode={IsCreatingNewNode}, PendingNode={PendingNode != null}, RenderedSections.Count={RenderedSections.Count}");
        StateHasChanged();
        Console.WriteLine($"HandleAddChild: ✅ StateHasChanged called - Inspector should now display creation form");
    }

    private void CancelNodeCreation()
    {
        IsCreatingNewNode = false;
        PendingNode = null;
        NewNodeName = "";
        NewNodeCode = "";
        NewNodeDescription = "";
        NewFieldType = "Text";
        
        RenderedSections = new List<PageSectionsResponceDTO>();
        SelectedNode = null;

        if (!IsInspectorPanelPinned)
        {
            IsInspectorPanelCollapsed = true;
        }

        StateHasChanged();
    }

    private async Task SaveNewNode(List<HiggsField> propertyFields)
    {
        if (PendingNode == null)
        {
            return;
        }
        
        var fieldValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        
        foreach (var field in propertyFields)
        {
            var fieldName = field.FieldName ?? field.EntityFieldName ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(fieldName))
            {
                fieldValues[fieldName] = field.Value ?? string.Empty;
            }
        }
        
        NewNodeName = GetFieldValue(fieldValues, "FeatureName", "PageTitle", "SectionTitle", "FieldName", "Name");
        NewNodeCode = GetFieldValue(fieldValues, "FeatureCode", "Code");
        NewNodeDescription = GetFieldValue(fieldValues, "Description");
        NewFieldType = GetFieldValue(fieldValues, "FieldType", "Type");
        
        if (string.IsNullOrWhiteSpace(NewNodeName))
        {
            NewNodeName = fieldValues.Values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "";
        }
        
        if (string.IsNullOrWhiteSpace(NewNodeName))
        {
            Console.WriteLine("SaveNewNode: Node name is required");
            return;
        }

        var rawParentId = ExtractRawId(PendingNode.ParentId);

        switch (PendingNode.Type)
        {
            case NodeType.Feature:
                await CreateFeature(rawParentId);
                break;
            case NodeType.Page:
                await CreatePage(rawParentId);
                break;
            case NodeType.Section:
                await CreateSection(rawParentId);
                break;
            case NodeType.Field:
                await CreateField(rawParentId);
                break;
        }

        IsCreatingNewNode = false;
        PendingNode = null;
        NewNodeName = "";
        NewNodeCode = "";
        NewNodeDescription = "";
        NewFieldType = "Text";
        
        RenderedSections = new List<PageSectionsResponceDTO>();
        SelectedNode = null;

        if (!IsInspectorPanelPinned)
        {
            IsInspectorPanelCollapsed = true;
        }

        if (ShowFormBuilderPanel && FormBuilderContext != null)
        {
            await LoadFormBuilderForNode(FormBuilderContext.NodeId, FormBuilderContext.NodeType);
        }

        StateHasChanged();
    }
    
    private async Task HandleSaveCompleted()
    {
        // Close the inspector panel
        if (!IsInspectorPanelPinned)
        {
            IsInspectorPanelCollapsed = true;
        }
        
        // For new node creation: Node is already added to hierarchy by SaveNewNode method
        // For editing existing nodes: Update the specific node with latest data
        if (!IsCreatingNewNode && SelectedNode != null && SelectedProduct != null)
        {
            await UpdateSingleNodeInHierarchy(SelectedNode);
        }
        
        // Clear the selected node and creation state
        SelectedNode = null;
        IsCreatingNewNode = false;
        PendingNode = null;
        RenderedSections = new List<PageSectionsResponceDTO>();
        
        StateHasChanged();
    }
    
    private async Task UpdateSingleNodeInHierarchy(SelectedNodeInfo nodeInfo)
    {
        var parts = nodeInfo.Id.Split("__");
        if (parts.Length < 3) return;
        
        var rawId = parts[2];
        if (!int.TryParse(rawId, out var entityId)) return;

        try
        {
            switch (nodeInfo.Type)
            {
                case NodeType.Feature:
                    await UpdateFeatureNode(entityId);
                    break;
                    
                case NodeType.Page:
                    await UpdatePageNode(entityId);
                    break;
                    
                case NodeType.Section:
                    await UpdateSectionNode(entityId);
                    break;
                    
                case NodeType.Field:
                    await UpdateFieldNode(entityId);
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating node in hierarchy: {ex.Message}");
            // If update fails, reload the entire hierarchy as fallback
            if (SelectedProduct != null)
            {
                await LoadProductHierarchy(SelectedProduct);
            }
        }
    }
    
    private async Task UpdateFeatureNode(int featureId)
    {
        var feature = SelectedProduct?.Features?.FirstOrDefault(f => f.Id == featureId.ToString());
        if (feature == null) return;
        
        // Fetch updated feature data from API
        var apiFeatures = await LicenseService.GetAllFeaturebyProduct(int.Parse(SelectedProduct.Id));
        var updatedFeature = apiFeatures?.FirstOrDefault(f => f.Id == featureId);
        
        if (updatedFeature != null)
        {
            // Update only the feature properties, keep existing children
            feature.FeatureName = updatedFeature.FeatureName ?? string.Empty;
            feature.FeatureCode = updatedFeature.FeatureCode ?? string.Empty;
            feature.FeatureOrder = updatedFeature.FeatureOrder;
            feature.WorkflowConfigJson = updatedFeature.WorkflowJson;
        }
    }
    
    private async Task UpdatePageNode(int pageId)
    {
        HierarchyPage? page = null;
        HierarchyFeature? parentFeature = null;
        
        // Find the page in hierarchy
        foreach (var feature in SelectedProduct?.Features ?? Enumerable.Empty<HierarchyFeature>())
        {
            page = feature.Pages?.FirstOrDefault(p => p.Id == pageId.ToString());
            if (page != null)
            {
                parentFeature = feature;
                break;
            }
        }
        
        if (page == null || parentFeature == null) return;
        
        // Fetch updated page data from API
        var apiPages = await LicenseService.GetAllPagebyFeature(int.Parse(parentFeature.Id));
        var updatedPage = apiPages?.FirstOrDefault(p => p.Id == pageId);
        
        if (updatedPage != null)
        {
            // Update only the page properties, keep existing children
            page.PageTitle = updatedPage.PageTitle ?? string.Empty;
            page.DisplayOrder = updatedPage.DisplayOrder;
            page.WorkflowConfigJson = updatedPage.WorkflowJson;
        }
    }
    
    private async Task UpdateSectionNode(int sectionId)
    {
        HierarchySection? section = null;
        HierarchyPage? parentPage = null;
        
        // Find the section in hierarchy
        foreach (var feature in SelectedProduct?.Features ?? Enumerable.Empty<HierarchyFeature>())
        {
            foreach (var page in feature.Pages ?? Enumerable.Empty<HierarchyPage>())
            {
                section = page.Sections?.FirstOrDefault(s => s.Id == sectionId.ToString());
                if (section != null)
                {
                    parentPage = page;
                    break;
                }
            }
            if (section != null) break;
        }
        
        if (section == null || parentPage == null) return;
        
        // Fetch updated section data from API
        var apiSections = await LicenseService.GetAllSectionbyPage(int.Parse(parentPage.Id));
        var updatedSection = apiSections?.FirstOrDefault(s => s.Id == sectionId);
        
        if (updatedSection != null)
        {
            // Update only the section properties, keep existing children
            section.PageTitle = updatedSection.PageTitle ?? string.Empty;
            section.DisplayOrder = updatedSection.DisplayOrder;
            section.WorkflowConfigJson = updatedSection.WorkflowJson;
        }
    }
    
    private async Task UpdateFieldNode(int fieldId)
    {
        HierarchyField? field = null;
        HierarchySection? parentSection = null;
        
        // Find the field in hierarchy
        foreach (var feature in SelectedProduct?.Features ?? Enumerable.Empty<HierarchyFeature>())
        {
            foreach (var page in feature.Pages ?? Enumerable.Empty<HierarchyPage>())
            {
                foreach (var section in page.Sections ?? Enumerable.Empty<HierarchySection>())
                {
                    field = section.Fields?.FirstOrDefault(f => f.Id == fieldId.ToString());
                    if (field != null)
                    {
                        parentSection = section;
                        break;
                    }
                }
                if (field != null) break;
            }
            if (field != null) break;
        }
        
        if (field == null || parentSection == null) return;
        
        // Fetch updated field data from API
        var apiFields = await LicenseService.GetAllFieldbySection(int.Parse(parentSection.Id));
        var updatedField = apiFields?.FirstOrDefault(f => f.Id == fieldId);
        
        if (updatedField != null)
        {
            // Update only the field properties
            field.FieldName = updatedField.FieldName ?? string.Empty;
            field.FieldType = updatedField.FieldType.ToString();
            field.DisplayOrder = updatedField.DisplayOrder ?? 0;
        }
    }
    
    private string GetFieldValue(Dictionary<string, string> fieldValues, params string[] possibleNames)
    {
        foreach (var name in possibleNames)
        {
            if (fieldValues.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }
        return string.Empty;
    }

    private async Task CreateFeature(string productId)
    {
        if (SelectedProduct == null || SelectedProduct.Id != productId) return;

        var newFeature = new HierarchyFeature
        {
            Id = Guid.NewGuid().ToString(),
            ProductId = productId,
            FeatureName = NewNodeName,
            FeatureCode = string.IsNullOrWhiteSpace(NewNodeCode) ? NewNodeName.Replace(" ", "").ToUpper() : NewNodeCode,
            Pages = new List<HierarchyPage>()
        };

        SelectedProduct.Features ??= new List<HierarchyFeature>();
        SelectedProduct.Features.Add(newFeature);

        ExpandedNodes.Add(CreatePrefixedId(NodeType.Product, SelectedProduct.Name, SelectedProduct.Id));
        ExpandedNodes.Add(CreatePrefixedId(NodeType.Feature, newFeature.FeatureName, newFeature.Id));

        await Task.Delay(100);
    }

    private async Task CreatePage(string featureId)
    {
        var feature = SelectedProduct?.Features?.FirstOrDefault(f => f.Id == featureId);
        if (feature == null) return;

        var newPage = new HierarchyPage
        {
            Id = Guid.NewGuid().ToString(),
            FeatureId = featureId,
            PageTitle = NewNodeName,
            Sections = new List<HierarchySection>()
        };

        feature.Pages ??= new List<HierarchyPage>();
        feature.Pages.Add(newPage);

        ExpandedNodes.Add(CreatePrefixedId(NodeType.Feature, feature.FeatureName, feature.Id));
        ExpandedNodes.Add(CreatePrefixedId(NodeType.Page, newPage.PageTitle, newPage.Id));

        await Task.Delay(100);
    }

    private async Task CreateSection(string pageId)
    {
        HierarchyPage? page = null;
        HierarchyFeature? parentFeature = null;

        foreach (var feature in SelectedProduct?.Features ?? Enumerable.Empty<HierarchyFeature>())
        {
            page = feature.Pages?.FirstOrDefault(p => p.Id == pageId);
            if (page != null)
            {
                parentFeature = feature;
                break;
            }
        }

        if (page == null) return;

        var newSection = new HierarchySection
        {
            Id = Guid.NewGuid().ToString(),
            PageId = pageId,
            PageTitle = NewNodeName,
            Fields = new List<HierarchyField>()
        };

        page.Sections ??= new List<HierarchySection>();
        page.Sections.Add(newSection);

        if (parentFeature != null)
        {
            ExpandedNodes.Add(CreatePrefixedId(NodeType.Feature, parentFeature.FeatureName, parentFeature.Id));
        }
        ExpandedNodes.Add(CreatePrefixedId(NodeType.Page, page.PageTitle, page.Id));
        ExpandedNodes.Add(CreatePrefixedId(NodeType.Section, newSection.PageTitle, newSection.Id));

        await Task.Delay(100);
    }

    private async Task CreateField(string sectionId)
    {
        HierarchySection? section = null;
        HierarchyPage? parentPage = null;
        HierarchyFeature? parentFeature = null;

        foreach (var feature in SelectedProduct?.Features ?? Enumerable.Empty<HierarchyFeature>())
        {
            foreach (var page in feature.Pages ?? Enumerable.Empty<HierarchyPage>())
            {
                section = page.Sections?.FirstOrDefault(s => s.Id == sectionId);
                if (section != null)
                {
                    parentPage = page;
                    parentFeature = feature;
                    break;
                }
            }
            if (section != null) break;
        }

        if (section == null) return;

        var newField = new HierarchyField
        {
            Id = Guid.NewGuid().ToString(),
            PageSectionId = sectionId,
            FieldName = NewNodeName,
            FieldType = NewFieldType
        };

        section.Fields ??= new List<HierarchyField>();
        section.Fields.Add(newField);

        if (parentFeature != null)
        {
            ExpandedNodes.Add(CreatePrefixedId(NodeType.Feature, parentFeature.FeatureName, parentFeature.Id));
        }
        if (parentPage != null)
        {
            ExpandedNodes.Add(CreatePrefixedId(NodeType.Page, parentPage.PageTitle, parentPage.Id));
        }
        ExpandedNodes.Add(CreatePrefixedId(NodeType.Section, section.PageTitle, section.Id));

        await Task.Delay(100);
    }

    private void AddFeature()
    {
        if (SelectedProduct == null) return;

        var productNode = new HierarchyProductNode(SelectedProduct);
        HandleAddChild(productNode).Wait();
    }

    private void AddPageToFeature(string prefixedNodeId)
    {
        var rawFeatureId = ExtractRawId(prefixedNodeId);
        var feature = SelectedProduct?.Features?.FirstOrDefault(f => f.Id == rawFeatureId);
        if (feature != null)
        {
            var featureNode = new HierarchyFeatureNode(feature);
            HandleAddChild(featureNode).Wait();
        }
    }

    private void AddSectionToPage(string prefixedNodeId)
    {
        var rawPageId = ExtractRawId(prefixedNodeId);
        HierarchyPage? page = null;

        foreach (var feature in SelectedProduct?.Features ?? Enumerable.Empty<HierarchyFeature>())
        {
            page = feature.Pages?.FirstOrDefault(p => p.Id == rawPageId);
            if (page != null) break;
        }

        if (page != null)
        {
            var pageNode = new HierarchyPageNode(page);
            HandleAddChild(pageNode).Wait();
        }
    }

    private void AddFieldToSection(string prefixedNodeId)
    {
        var rawSectionId = ExtractRawId(prefixedNodeId);
        HierarchySection? section = null;

        foreach (var feature in SelectedProduct?.Features ?? Enumerable.Empty<HierarchyFeature>())
        {
            foreach (var page in feature.Pages ?? Enumerable.Empty<HierarchyPage>())
            {
                section = page.Sections?.FirstOrDefault(s => s.Id == rawSectionId);
                if (section != null) break;
            }
            if (section != null) break;
        }

        if (section != null)
        {
            var sectionNode = new HierarchySectionNode(section);
            HandleAddChild(sectionNode).Wait();
        }
    }

    private void EditNode(string prefixedNodeId, string nodeName, NodeType nodeType)
    {
        var rawNodeId = ExtractRawId(prefixedNodeId);
        if (nodeType is NodeType.Page or NodeType.Section or NodeType.Field && OpenProperties(rawNodeId, nodeName, nodeType)) return;
        EditingNodeId = rawNodeId;
        EditingName = nodeName;
        EditingNodeType = nodeType;
        DialogTitle = $"Edit {GetNodeTypeName(nodeType)}";

        if (nodeType == NodeType.Product)
        {
            var product = Products.FirstOrDefault(p => p.Id == rawNodeId);
            if (product != null)
            {
                EditingCode = product.Code;
                EditingProductType = product.ProductType;
            }
        }
        else
        {
            EditingCode = "";
            EditingProductType = 0;
        }

        ShowEditDialog = true;
        StateHasChanged();
    }

    private void EditNodeFromAdapter(IHierarchyNode node)
    {
        ActiveMenuNodeId = null;
        EditNode(node.Id, node.Title, GetNodeType(node));
    }

    private async Task DeleteNode(string prefixedNodeId, NodeType nodeType)
    {
        var rawNodeId = ExtractRawId(prefixedNodeId);
        await Task.Delay(500);

        switch (nodeType)
        {
            case NodeType.Product:
                Products.RemoveAll(p => p.Id == rawNodeId);
                break;
            case NodeType.Feature:
                if (SelectedProduct != null)
                {
                    SelectedProduct.Features.RemoveAll(f => f.Id == rawNodeId);
                }
                break;
            case NodeType.Page:
                foreach (var feature in Products.SelectMany(p => p.Features))
                {
                    feature.Pages.RemoveAll(pg => pg.Id == rawNodeId);
                }
                break;
            case NodeType.Section:
                foreach (var feature in Products.SelectMany(p => p.Features))
                {
                    foreach (var page in feature.Pages)
                    {
                        page.Sections.RemoveAll(s => s.Id == rawNodeId);
                    }
                }
                break;
            case NodeType.Field:
                foreach (var feature in Products.SelectMany(p => p.Features))
                {
                    foreach (var page in feature.Pages)
                    {
                        foreach (var section in page.Sections)
                        {
                            section.Fields.RemoveAll(f => f.Id == rawNodeId);
                        }
                    }
                }
                break;
        }

        StateHasChanged();
    }

    private void DeleteNodeFromAdapter(IHierarchyNode node)
    {
        ActiveMenuNodeId = null;
        DeleteNode(node.Id, GetNodeType(node));
    }

    #endregion

    #region Event Handlers

    private async Task HandleNodeClick(IHierarchyNode node)
    {
        if (node.IsPending)
        {
            SelectedPendingRef = node.Id.Split("__").Last().StartsWith(DesignProposalMapper.PendingPrefix)
                ? node.Id.Split("__").Last()[DesignProposalMapper.PendingPrefix.Length..] : null;
            StateHasChanged();
            return;
        }
        var nodeType = GetNodeType(node);
        var rawNodeId = ExtractRawId(node.Id);

        IsCreatingNewNode = false;
        PendingNode = null;
        
        SelectedNode = new SelectedNodeInfo
        {
            Id = node.Id,
            Title = node.Title,
            Type = nodeType
        };

        if (!IsProductPanelPinned)
        {
            IsProductPanelCollapsed = true;
        }

        var workflowJson = GetNodeWorkflowJson(rawNodeId, nodeType);
        
        // A page, section or field with no workflow at all still has settings: open the generic properties panel.
        if (string.IsNullOrWhiteSpace(workflowJson) && nodeType is NodeType.Page or NodeType.Section or NodeType.Field && OpenProperties(rawNodeId, node.Title, nodeType)) return;

        // Check workflow configuration before rendering
        bool isWorkflowValid = CheckWorkflowConfigurationForNode(workflowJson, nodeType);

        if (!isWorkflowValid)
        {
            // Don't open inspector panel if workflow is not valid
            RenderedSections = new List<PageSectionsResponceDTO>();
            // A page, section or field with no workflow still has settings: open the generic properties panel.
            if (nodeType is NodeType.Page or NodeType.Section or NodeType.Field && OpenProperties(rawNodeId, node.Title, nodeType)) return;
            ShowToast($"Inspector panel cannot open. Please configure a workflow with OnLoad event and OnRender action for this {GetNodeTypeName(nodeType).ToLower()}.", HiggsToastType.Info);
            StateHasChanged();
            return;
        }

        try
        {
            Console.WriteLine($"HandleNodeClick: Rendering workflow for {nodeType} {rawNodeId} (EDIT MODE)");
            
            var renderedSections = await PageWorkflowService.RenderPageWorkflow(
                rawNodeId, 
                nodeType.ToString(), 
                workflowJson,
                isCreationMode: false);

            if (renderedSections != null && renderedSections.Any())
            {
                RenderedSections = renderedSections;
                Console.WriteLine($"HandleNodeClick: Loaded {renderedSections.Count} rendered sections for inspector");
                
                // Only open inspector panel if we have rendered sections
                if (!IsInspectorPanelPinned)
                {
                    IsInspectorPanelCollapsed = false;
                }
            }
            else
            {
                RenderedSections = new List<PageSectionsResponceDTO>();
                Console.WriteLine("HandleNodeClick: No rendered sections returned from workflow");
                ShowToast($"No fields rendered for this {GetNodeTypeName(nodeType).ToLower()}. Check the OnRender action configuration.", HiggsToastType.Warning);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"HandleNodeClick: Error rendering workflow - {ex.Message}");
            RenderedSections = new List<PageSectionsResponceDTO>();
            ShowToast($"Error rendering workflow: {ex.Message}", HiggsToastType.Error);
        }

        StateHasChanged();
    }

    private async Task HandleNodeToggle(IHierarchyNode node)
    {
        StateHasChanged();
    }

    private async Task HandleNodeContextMenu((IHierarchyNode node, MouseEventArgs args) data)
    {
        if (!data.node.ShowContextMenu)
        {
            return;
        }

        if (ActiveMenuNodeId == data.node.Id)
        {
            ActiveMenuNodeId = null;
        }
        else
        {
            ActiveMenuNodeId = data.node.Id;
        }

        ShowLayoutMenu = false;
        StateHasChanged();
    }

    private async Task HandleProductContextMenu((HierarchyProduct product, MouseEventArgs args) data)
    {
        var menuId = $"product-{data.product.Id}";

        if (ActiveMenuNodeId == menuId)
        {
            ActiveMenuNodeId = null;
        }
        else
        {
            ActiveMenuNodeId = menuId;
        }

        ShowLayoutMenu = false;
        StateHasChanged();
    }

    private async Task HandleTabChanged(string tab)
    {
        ActiveInspectorTab = tab;
        StateHasChanged();
    }

    private async Task HandleSubTabChanged(string subTab)
    {
        ActiveInspectorSubTab = subTab;
        StateHasChanged();
    }

    private async Task HandleInspectorPinChanged(bool pinned)
    {
        IsInspectorPanelCollapsed = true;
        StateHasChanged();
    }

    private async Task HandleInspectorCollapseChanged(bool collapsed)
    {
        IsInspectorPanelCollapsed = collapsed;
        StateHasChanged();
    }

    private async Task HandleProductPanelPinChanged(bool pinned)
    {
        IsProductPanelPinned = pinned;

        if (!pinned)
        {
            IsProductPanelCollapsed = true;
        }
        else
        {
            IsProductPanelCollapsed = false;
        }

        StateHasChanged();
    }

    private Task HandleContextMenuItemClick(HiggsContextMenuItem item)
    {
        return Task.CompletedTask;
    }

    #endregion

    #region Context Menu

    private void ToggleNodeContextMenu(IHierarchyNode node)
    {
        if (!node.ShowContextMenu)
        {
            return;
        }

        if (ActiveMenuNodeId == node.Id)
        {
            ActiveMenuNodeId = null;
        }
        else
        {
            ActiveMenuNodeId = node.Id;
        }

        ShowLayoutMenu = false;
        StateHasChanged();
    }

    private List<HiggsContextMenuItem> GetContextMenuItems(IHierarchyNode node, NodeType nodeType)
    {
        var builder = new HiggsContextMenuBuilder();

        switch (nodeType)
        {
            case NodeType.Product:
                builder
                    .AddItem("Edit Product", () => { EditNodeFromAdapter(node); ActiveMenuNodeId = null; }, "fe fe-edit-2")
                    .AddItem("Add Feature", () => { AddFeature(); ActiveMenuNodeId = null; }, "fe fe-plus")
                    .AddItem("Workflow", () => BindWorkflow(node.Id, nodeType), "fe fe-git-branch")
                    .AddItem("Copy Workflow", () => { CopyWorkflow(node.Id, nodeType); ActiveMenuNodeId = null; }, "fe fe-copy")
                    .AddItem("Preview", () => PreviewNode(node.Id, nodeType), "fe fe-eye")
                    .AddItem("Publish", () => PublishNode(node.Id, nodeType), "fe fe-upload-cloud")
                    .AddDivider()
                    .AddDangerItem("Delete", () => { DeleteNodeFromAdapter(node); ActiveMenuNodeId = null; }, "fe fe-trash-2");
                break;

            case NodeType.Feature:
                builder
                    .AddItem("Edit Feature", () => { EditNodeFromAdapter(node); ActiveMenuNodeId = null; }, "fe fe-edit-2")
                    .AddItem("Add Page", () => { AddPageToFeature(node.Id); ActiveMenuNodeId = null; }, "fe fe-plus")
                    .AddItem("Feature Workflow", () => BindWorkflow(node.Id, nodeType), "fe fe-git-branch")
                    .AddItem("Copy Workflow", () => { CopyWorkflow(node.Id, nodeType); ActiveMenuNodeId = null; }, "fe fe-copy")
                    .AddDivider()
                    .AddDangerItem("Delete", () => { DeleteNodeFromAdapter(node); ActiveMenuNodeId = null; }, "fe fe-trash-2");
                break;

            case NodeType.Page:
                builder
                    .AddItem("Edit Page", () => { EditNodeFromAdapter(node); ActiveMenuNodeId = null; }, "fe fe-edit-2")
                    .AddItem("Add Section", () => { AddSectionToPage(node.Id); ActiveMenuNodeId = null; }, "fe fe-plus")
                    .AddItem("Page Workflow", () => BindWorkflow(node.Id, nodeType), "fe fe-git-branch")
                    .AddItem("Copy Workflow", () => { CopyWorkflow(node.Id, nodeType); ActiveMenuNodeId = null; }, "fe fe-copy")
                    .AddDivider()
                    .AddItem("Page Builder", () => OpenPageBuilder(node.Id), "fe fe-layout")
                    .AddDivider()
                    .AddDangerItem("Delete", () => { DeleteNodeFromAdapter(node); ActiveMenuNodeId = null; }, "fe fe-trash-2");
                break;

            case NodeType.Section:
                builder
                    .AddItem("Edit Section", () => { EditNodeFromAdapter(node); ActiveMenuNodeId = null; }, "fe fe-edit-2")
                    .AddItem("Add Field", () => { AddFieldToSection(node.Id); ActiveMenuNodeId = null; }, "fe fe-plus")
                    .AddItem("Section Workflow", () => BindWorkflow(node.Id, nodeType), "fe fe-git-branch")
                    .AddItem("Copy Workflow", () => { CopyWorkflow(node.Id, nodeType); ActiveMenuNodeId = null; }, "fe fe-copy")
                    .AddDivider()
                    .AddItem("Form Builder", () => OpenFormBuilder(node.Id), "fe fe-file-text")
                    .AddDivider()
                    .AddDangerItem("Delete", () => { DeleteNodeFromAdapter(node); ActiveMenuNodeId = null; }, "fe fe-trash-2");
                break;

            case NodeType.Field:
                builder
                    .AddItem("Edit Field", () => { EditNodeFromAdapter(node); ActiveMenuNodeId = null; }, "fe fe-edit-2")
                    .AddDivider()
                    .AddDangerItem("Delete", () => { DeleteNodeFromAdapter(node); ActiveMenuNodeId = null; }, "fe fe-trash-2");
                break;
        }

        return builder.Build();
    }

    private List<HiggsContextMenuItem> GetProductContextMenuItems(HierarchyProduct product)
    {
        var builder = new HiggsContextMenuBuilder();

        builder
            .AddItem("Edit Product", () => { EditProduct(product.Id); ActiveMenuNodeId = null; }, "fe fe-edit-2")
            .AddItem("Add Feature", () => { AddFeature(); ActiveMenuNodeId = null; }, "fe fe-plus")
            .AddItem("Workflow", () => BindWorkflow(product.Id, NodeType.Product), "fe fe-git-branch")
            .AddItem("Preview", () => PreviewNode(product.Id, NodeType.Product), "fe fe-eye")
            .AddItem("Publish", () => PublishNode(product.Id, NodeType.Product), "fe fe-upload-cloud");

        return builder.Build();
    }

    #endregion

    #region UI Actions

    private void CollapseAll()
    {
        if (SelectedProduct != null)
        {
            ExpandedNodes.Clear();
            ExpandedNodes.Add(CreatePrefixedId(NodeType.Product, SelectedProduct.Name, SelectedProduct.Id));
            StateHasChanged();
        }
    }

    private void ExpandAll()
    {
        if (SelectedProduct != null && SelectedProduct.Features != null)
        {
            foreach (var feature in SelectedProduct.Features.OrderBy(f => f.FeatureOrder))
            {
                ExpandedNodes.Add(CreatePrefixedId(NodeType.Feature, feature.FeatureName, feature.Id));

                if (feature.Pages != null)
                {
                    foreach (var page in feature.Pages.OrderBy(p => p.DisplayOrder))
                    {
                        ExpandedNodes.Add(CreatePrefixedId(NodeType.Page, page.PageTitle, page.Id));

                        if (page.Sections != null)
                        {
                            foreach (var section in page.Sections.OrderBy(s => s.DisplayOrder))
                            {
                                ExpandedNodes.Add(CreatePrefixedId(NodeType.Section, section.PageTitle, section.Id));

                                if (section.Fields != null)
                                {
                                    foreach (var field in section.Fields.OrderBy(f => f.DisplayOrder))
                                    {
                                        ExpandedNodes.Add(CreatePrefixedId(NodeType.Field, field.FieldName, field.Id));
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        StateHasChanged();
    }
    
    private void ExpandToLevel(int level)
    {
        if (SelectedProduct == null) return;
        
        ActiveHierarchyLevel = level;
        
        ExpandedNodes.Clear();
        
        if (SelectedProduct.Features != null)
        {
            if (level >= 2)
            {
                foreach (var feature in SelectedProduct.Features.OrderBy(f => f.FeatureOrder))
                {
                    ExpandedNodes.Add(CreatePrefixedId(NodeType.Feature, feature.FeatureName, feature.Id));

                    if (level >= 3 && feature.Pages != null)
                    {
                        foreach (var page in feature.Pages.OrderBy(p => p.DisplayOrder))
                        {
                            ExpandedNodes.Add(CreatePrefixedId(NodeType.Page, page.PageTitle, page.Id));

                            if (level >= 4 && page.Sections != null)
                            {
                                foreach (var section in page.Sections.OrderBy(s => s.DisplayOrder))
                                {
                                    ExpandedNodes.Add(CreatePrefixedId(NodeType.Section, section.PageTitle, section.Id));
                                }
                            }
                        }
                    }
                }
            }
        }
        
        ShowHierarchyLevelMenu = false;
        StateHasChanged();
    }
    
    private void ClearLevelFilter()
    {
        ActiveHierarchyLevel = null;
        ShowHierarchyLevelMenu = false;
        StateHasChanged();
    }

    private void ToggleProductPanel()
    {
        IsProductPanelCollapsed = !IsProductPanelCollapsed;
        StateHasChanged();
    }

    private void ToggleInspectorPanel()
    {
        IsInspectorPanelCollapsed = !IsInspectorPanelCollapsed;
        StateHasChanged();
    }
    
    private void ToggleWorkflowJsonPanel()
    {
        IsWorkflowJsonPanelCollapsed = !IsWorkflowJsonPanelCollapsed;
        StateHasChanged();
    }

    private void ToggleLayoutMenu()
    {
        ShowLayoutMenu = !ShowLayoutMenu;

        if (ShowLayoutMenu && ActiveMenuNodeId != null)
        {
            ActiveMenuNodeId = null;
        }
        
        if (ShowLayoutMenu && ShowHierarchyLevelMenu)
        {
            ShowHierarchyLevelMenu = false;
        }

        StateHasChanged();
    }
    
    private void ToggleHierarchyLevelMenu()
    {
        ShowHierarchyLevelMenu = !ShowHierarchyLevelMenu;

        if (ShowHierarchyLevelMenu && ActiveMenuNodeId != null)
        {
            ActiveMenuNodeId = null;
        }
        
        if (ShowHierarchyLevelMenu && ShowLayoutMenu)
        {
            ShowLayoutMenu = false;
        }

        StateHasChanged();
    }

    private void ChangeLayout(HierarchyLayout layout)
    {
        LayoutMode = layout;
        ShowLayoutMenu = false;
        StateHasChanged();
    }

    private void CloseAllDropdowns()
    {
        if (ShowLayoutMenu)
        {
            ShowLayoutMenu = false;
        }
        
        if (ShowHierarchyLevelMenu)
        {
            ShowHierarchyLevelMenu = false;
        }

        if (ActiveMenuNodeId != null)
        {
            ActiveMenuNodeId = null;
        }

        StateHasChanged();
    }

    #endregion

    #region Dialog Management

    private void CloseDialog()
    {
        ShowEditDialog = false;
        StateHasChanged();
    }

    private string NewProductShort = "", NewProductRoute = "";
    private string? NewProductError;
    private bool NewProductBusy;

    private async Task SaveDialog()
    {
        if (EditingNodeType != NodeType.Product) { ShowEditDialog = false; return; }

        var existing = Products.FirstOrDefault(p => p.Id == EditingNodeId);
        if (existing != null)
        {
            existing.Name = EditingName;
            existing.Code = EditingCode;
            existing.ProductType = EditingProductType;
            ShowEditDialog = false;
            StateHasChanged();
            return;
        }

        // A new product is saved through the Platform API; nothing is kept only in the page.
        if (string.IsNullOrWhiteSpace(EditingName)) { NewProductError = "Give the product a name."; return; }
        NewProductBusy = true; NewProductError = null;
        var result = await QuickAdd.AddProductAsync(1, EditingName.Trim(), EditingCode, NewProductShort, EditingProductType, NewProductRoute);
        NewProductBusy = false;
        if (!result.Ok) { NewProductError = result.Error; return; }
        ShowEditDialog = false;
        var name = EditingName.Trim();
        await LoadProductsFromAPI();
        var created = Products.FirstOrDefault(p => p.Id == result.Id.ToString()) ?? Products.FirstOrDefault(p => p.Name == name);
        if (created != null) await SelectProduct(created);
        ShowToast($"Product \"{name}\" created.", HiggsToastType.Success);
        StateHasChanged();
    }

    #endregion

    #region Workflow and Actions

    private void SaveDraft()
    {
        // Every designer saves its rows as you edit; the draft is the live Studio tables.
        ShowToast("Changes are saved as you edit. Use Publish to create a version the product can run.", HiggsToastType.Info);
    }

    private bool ShowRuntimePreview;

    private void RuntimePreview() { if (SelectedProduct != null) ShowRuntimePreview = true; }

    #region Publish

    // Quick add: standard fields only, for a parent without an OnLoad/OnRender workflow.
    private bool ShowQuickAdd, QuickAddRequired, QuickAddBusy;
    private string QuickAddParentId = "", QuickAddName = "", QuickAddText = "";
    private NodeType QuickAddType;
    private int QuickAddFieldType = 1;
    private string? QuickAddError;

    private async Task SaveQuickAdd()
    {
        if (SelectedProduct == null) return;
        if (string.IsNullOrWhiteSpace(QuickAddName)) { QuickAddError = "Give it a name."; return; }
        if (!int.TryParse(QuickAddParentId, out var parentId)) { QuickAddError = "Cannot tell which item this belongs to."; return; }
        var wanted = QuickAddName.Trim();
        bool Same(string? x) => string.Equals(x?.Trim(), wanted, StringComparison.OrdinalIgnoreCase);
        var clash = QuickAddType switch
        {
            NodeType.Feature => SelectedProduct.Features?.Any(f => Same(f.FeatureName)) == true,
            NodeType.Page => SelectedProduct.Features?.FirstOrDefault(f => f.Id == QuickAddParentId)?.Pages?.Any(p => Same(p.PageTitle)) == true,
            NodeType.Section => SelectedProduct.Features?.SelectMany(f => f.Pages ?? new()).FirstOrDefault(p => p.Id == QuickAddParentId)?.Sections?.Any(x => Same(x.PageTitle)) == true,
            _ => false
        };
        if (clash) { QuickAddError = $"There is already a {GetNodeTypeName(QuickAddType).ToLower()} called \"{wanted}\" here. Use another name."; return; }
        QuickAddBusy = true; QuickAddError = null;
        var productId = int.Parse(SelectedProduct.Id);
        var name = QuickAddName.Trim();
        var text = string.IsNullOrWhiteSpace(QuickAddText) ? null : QuickAddText.Trim();
        QuickAddClient.Result result;
        switch (QuickAddType)
        {
            case NodeType.Feature:
                result = await QuickAdd.AddFeatureAsync(parentId, name, text, (SelectedProduct.Features?.Count ?? 0) + 1); break;
            case NodeType.Page:
            {
                var feature = SelectedProduct.Features?.FirstOrDefault(f => f.Id == QuickAddParentId);
                result = await QuickAdd.AddPageAsync(productId, parentId, name, text, null, (feature?.Pages?.Count ?? 0) + 1); break;
            }
            case NodeType.Section:
            {
                var page = SelectedProduct.Features?.SelectMany(f => f.Pages ?? new()).FirstOrDefault(p => p.Id == QuickAddParentId);
                result = await QuickAdd.AddSectionAsync(parentId, name, text, (page?.Sections?.Count ?? 0) + 1); break;
            }
            default:
            {
                var section = SelectedProduct.Features?.SelectMany(f => f.Pages ?? new()).SelectMany(p => p.Sections ?? new()).FirstOrDefault(s => s.Id == QuickAddParentId);
                result = await QuickAdd.AddFieldAsync(parentId, name, QuickAddFieldType, QuickAddRequired, (section?.Fields?.Count ?? 0) + 1); break;
            }
        }
        QuickAddBusy = false;
        if (!result.Ok) { QuickAddError = result.Error; return; }
        ShowQuickAdd = false;
        await LoadProductHierarchy(SelectedProduct);
        ExpandedNodes.Add(CreatePrefixedId(NodeType.Product, SelectedProduct.Name, SelectedProduct.Id));
        ShowToast($"{GetNodeTypeName(QuickAddType)} \"{name}\" saved to the draft.", HiggsToastType.Success);
        StateHasChanged();
    }

    /// <summary>Where to fix a publish problem, in words. The path looks like "page:25" or "menu:3,menu:4".</summary>
    private string WhereToFix(string path)
    {
        var first = (path ?? "").Split(',')[0];
        var kind = first.Split(':')[0];
        var id = first.Contains(':') ? first[(first.IndexOf(':') + 1)..] : "";
        var extra = (path ?? "").Contains(',') ? $" (and {(path ?? "").Split(',').Length - 1} more)" : "";
        var feature = SelectedProduct?.Features?.FirstOrDefault(f => f.Id == id);
        var page = SelectedProduct?.Features?.SelectMany(f => f.Pages ?? new()).FirstOrDefault(p => p.Id == id);
        return kind switch
        {
            "menu" => "Fix in Menus" + extra,
            "role" => "Fix in Roles" + extra,
            "feature" => $"Fix in the builder: feature {(feature != null ? "\"" + feature.FeatureName + "\"" : id)}" + extra,
            "page" => $"Fix in the builder: page {(page != null ? "\"" + page.PageTitle + "\"" : id)}" + extra,
            "section" => $"Fix in the builder: section {id}" + extra,
            "field" => $"Fix in the builder: field {id}" + extra,
            _ => "Fix in the product settings"
        };
    }

    private static string? WhereLink(string path) => (path ?? "").Split(':')[0] switch
    {
        "menu" => "/studio/navigation",
        "role" => "/studio/roles",
        _ => null
    };

    // Jump to: find a feature, page or section by name in a big product, open its parents and scroll to it.
    private string JumpText = "";

    private IEnumerable<string> JumpNames =>
        (SelectedProduct?.Features ?? new List<HierarchyFeature>())
            .SelectMany(f => new[] { f.FeatureName }.Concat((f.Pages ?? new()).SelectMany(p => new[] { p.PageTitle }.Concat((p.Sections ?? new()).Select(s => s.PageTitle)))))
            .Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().OrderBy(n => n);

    private async Task JumpTo(string text)
    {
        JumpText = text;
        var name = text.Trim();
        if (name.Length == 0 || SelectedProduct?.Features == null) return;
        ExpandedNodes.Add(CreatePrefixedId(NodeType.Product, SelectedProduct.Name, SelectedProduct.Id));
        foreach (var f in SelectedProduct.Features)
        {
            var fid = CreatePrefixedId(NodeType.Feature, f.FeatureName, f.Id);
            if (string.Equals(f.FeatureName, name, StringComparison.OrdinalIgnoreCase)) { await ScrollToNode(name); return; }
            foreach (var p in f.Pages ?? new())
            {
                var pid = CreatePrefixedId(NodeType.Page, p.PageTitle, p.Id);
                if (string.Equals(p.PageTitle, name, StringComparison.OrdinalIgnoreCase))
                { ExpandedNodes.Add(fid); await ScrollToNode(name); return; }
                foreach (var s in p.Sections ?? new())
                    if (string.Equals(s.PageTitle, name, StringComparison.OrdinalIgnoreCase))
                    { ExpandedNodes.Add(fid); ExpandedNodes.Add(pid); await ScrollToNode(name); return; }
            }
        }
    }

    private async Task ScrollToNode(string title)
    {
        StateHasChanged();
        await Task.Delay(250);
        await JSRuntime.InvokeVoidAsync("eval",
            "(function(t){var n=[...document.querySelectorAll('.workflow-node-title')].find(function(e){return e.textContent.trim().toLowerCase()===t.toLowerCase();});" +
            "if(!n)return;var c=n.closest('.workflow-node');n.scrollIntoView({block:'center',inline:'center',behavior:'smooth'});" +
            "c.style.transition='box-shadow .3s';c.style.boxShadow='0 0 0 3px #2563eb';setTimeout(function(){c.style.boxShadow='';},2200);})(" +
            System.Text.Json.JsonSerializer.Serialize(title) + ");");
    }

    private bool ShowPublishDialog;
    private bool IsPublishChecking;
    private bool IsPublishing;
    private string PublishProductName = "";
    private int PublishProductId;
    private PublishCheckResultDto? PublishCheck;
    private PublishedSnapshotDto? PublishedSnapshot;
    private string? PublishError;

    private bool CanConfirmPublish =>
        !IsPublishChecking && !IsPublishing && PublishedSnapshot == null && PublishError == null
        && PublishCheck is { IsValid: true };

    private async Task Publish()
    {
        await OpenPublishDialog(SelectedProduct);
    }

    private async Task OpenPublishDialog(HierarchyProduct? product)
    {
        if (product == null || !int.TryParse(product.Id, out var productId))
        {
            ShowToast("Save the product first, then publish it.", HiggsToastType.Warning);
            return;
        }

        PublishProductId = productId;
        PublishProductName = product.Name;
        PublishCheck = null;
        PublishedSnapshot = null;
        PublishError = null;
        ShowPublishDialog = true;
        IsPublishChecking = true;
        StateHasChanged();

        try
        {
            PublishCheck = await LicenseService.ValidatePublishAsync(productId);
        }
        catch (Exception ex)
        {
            PublishError = $"Could not run the publish checks: {ex.Message}";
        }
        finally
        {
            IsPublishChecking = false;
            StateHasChanged();
        }
    }

    private async Task ConfirmPublish()
    {
        if (!CanConfirmPublish) return;

        IsPublishing = true;
        StateHasChanged();
        try
        {
            var outcome = await LicenseService.PublishProductAsync(PublishProductId);
            if (outcome.Succeeded)
            {
                PublishedSnapshot = outcome.Snapshot;
                PublishCheck!.Warnings = outcome.Snapshot!.Warnings.Count > 0 ? outcome.Snapshot.Warnings : PublishCheck.Warnings;
                ShowToast($"Published {PublishProductName} as version {outcome.Snapshot!.Version}.", HiggsToastType.Success);
            }
            else if (outcome.Blocked != null)
            {
                PublishCheck = outcome.Blocked; // the API found problems the first check did not
            }
            else
            {
                PublishError = outcome.Error;
            }
        }
        catch (Exception ex)
        {
            PublishError = $"Publish failed: {ex.Message}";
        }
        finally
        {
            IsPublishing = false;
            StateHasChanged();
        }
    }

    private void ClosePublishDialog()
    {
        if (IsPublishing) return;
        ShowPublishDialog = false;
        StateHasChanged();
    }

    private Task RecheckPublish() => OpenPublishDialog(Products.FirstOrDefault(p => p.Id == PublishProductId.ToString()));

    #endregion

    private async void BindWorkflow(string nodeId, NodeType nodeType)
    {
        var rawNodeId = ExtractRawId(nodeId);
        ActiveMenuNodeId = null;

        await LoadWorkflowForNode(rawNodeId, nodeType);

        ShowWorkflowPanel = true;
        ShowFormBuilderPanel = false;
        FormBuilderContext = null;

        if (!IsInspectorPanelPinned)
        {
            IsInspectorPanelCollapsed = true;
        }

        StateHasChanged();
    }

    private async void CopyWorkflow(string nodeId, NodeType nodeType)
    {
        var rawNodeId = ExtractRawId(nodeId);
        var workflowJson = GetNodeWorkflowJson(rawNodeId, nodeType);
        
        if (string.IsNullOrWhiteSpace(workflowJson))
        {
            ShowToast($"No workflow found for this {GetNodeTypeName(nodeType).ToLower()}.", HiggsToastType.Warning);
            StateHasChanged();
            return;
        }

        try
        {
            await JSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", workflowJson);
            ShowToast($"Workflow copied to clipboard!", HiggsToastType.Success);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error copying workflow: {ex.Message}");
            ShowToast($"Error copying workflow: {ex.Message}", HiggsToastType.Error);
        }
        
        StateHasChanged();
    }

    private void PreviewNode(string nodeId, NodeType nodeType)
    {
        ActiveMenuNodeId = null;
        StateHasChanged();
    }

    private async Task PublishNode(string nodeId, NodeType nodeType)
    {
        ActiveMenuNodeId = null;
        // A version always holds the whole product, so publishing from any node publishes the selected product.
        var product = nodeType == NodeType.Product
            ? Products.FirstOrDefault(p => p.Id == ExtractRawId(nodeId)) ?? SelectedProduct
            : SelectedProduct;
        await OpenPublishDialog(product);
    }

    private async void OpenPageBuilder(string nodeId)
    {
        var rawNodeId = ExtractRawId(nodeId);
        ActiveMenuNodeId = null;
        
        await LoadFormBuilderForNode(rawNodeId, NodeType.Page);
        ShowFormBuilderPanel = true;
        
        ShowWorkflowPanel = false;
        WorkflowContext = null;
        
        if (!IsInspectorPanelPinned)
        {
            IsInspectorPanelCollapsed = true;
        }
        
        StateHasChanged();
    }

    private async void OpenFormBuilder(string nodeId)
    {
        var rawNodeId = ExtractRawId(nodeId);
        ActiveMenuNodeId = null;
        
        await LoadFormBuilderForNode(rawNodeId, NodeType.Section);
        ShowFormBuilderPanel = true;
        
        ShowWorkflowPanel = false;
        WorkflowContext = null;
        
        if (!IsInspectorPanelPinned)
        {
            IsInspectorPanelCollapsed = true;
        }
        
        StateHasChanged();
    }

    #endregion

    #region Workflow Management

    private async Task LoadWorkflowForNode(string nodeId, NodeType nodeType)
    {
        WorkflowContext = new WorkflowNodeContext
        {
            NodeId = nodeId,
            NodeTitle = GetNodeTitle(nodeId, nodeType),
            NodeType = nodeType
        };

        var workflowJson = GetNodeWorkflowJson(nodeId, nodeType);
        
        if (!string.IsNullOrEmpty(workflowJson))
        {
            try
            {
                var options = new System.Text.Json.JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never
                };
                
                WorkflowDefinition = System.Text.Json.JsonSerializer.Deserialize<WorkflowDefinition>(workflowJson, options) ?? new WorkflowDefinition();
                
                if (WorkflowDefinition.Events == null)
                {
                    WorkflowDefinition.Events = new Dictionary<string, List<WorkflowAction>>();
                }
                
                if (WorkflowDefinition.RouteRules == null)
                {
                    WorkflowDefinition.RouteRules = new List<RouteRule>();
                }
                
                if (WorkflowDefinition.AssignmentRules == null)
                {
                    WorkflowDefinition.AssignmentRules = new List<AssignmentRule>();
                }
                
                WorkflowTriggers = new List<WorkflowTrigger>();
                
                if (WorkflowDefinition.Events != null && WorkflowDefinition.Events.Any())
                {
                    foreach (var eventEntry in WorkflowDefinition.Events)
                    {
                        if (string.IsNullOrWhiteSpace(eventEntry.Key))
                        {
                            continue;
                        }
                        
                        string displayName = eventEntry.Key;
                        string description = $"Event: {eventEntry.Key}";
                        string icon = "fe-zap";
                        
                        if (eventEntry.Key == "OnLoad")
                        {
                            displayName = "On Load";
                            description = "When page is initialized";
                        }
                        else if (eventEntry.Key == "OnSave")
                        {
                            displayName = "On Save";
                            description = "Runs when page is saved";
                            icon = "fe-save";
                        }
                        else if (eventEntry.Key == "OnFieldChange")
                        {
                            displayName = "On Field Change";
                            description = "React to field value changes";
                            icon = "fe-edit";
                        }
                        else if (eventEntry.Key == "OnStageChange")
                        {
                            displayName = "On Stage Change";
                            description = "When stage changes";
                            icon = "fe-git-branch";
                        }
                        else if (eventEntry.Key == "OnTimer")
                        {
                            displayName = "On Timer";
                            description = "Trigger after a delay";
                            icon = "fe-clock";
                        }
                        else if (eventEntry.Key.StartsWith("OnFieldChange_"))
                        {
                            var fieldName = eventEntry.Key.Substring("OnFieldChange_".Length);
                            displayName = $"On {fieldName} Change";
                            description = $"When {fieldName} field value changes";
                            icon = "fe-edit";
                        }
                        else
                        {
                            displayName = eventEntry.Key.Replace("On", "On ");
                            description = $"Custom event: {eventEntry.Key}";
                        }
                        
                        var trigger = new WorkflowTrigger
                        {
                            Id = Guid.NewGuid().ToString(),
                            Name = displayName,
                            Type = eventEntry.Key,
                            Description = description,
                            Icon = icon,
                            Actions = eventEntry.Value ?? new List<WorkflowAction>(),
                            IsExpanded = false
                        };
                        WorkflowTriggers.Add(trigger);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deserializing workflow JSON: {ex.Message}");
                WorkflowDefinition = new WorkflowDefinition
                {
                    Stage = "Draft",
                    Events = new Dictionary<string, List<WorkflowAction>>(),
                    RouteRules = new List<RouteRule>(),
                    AssignmentRules = new List<AssignmentRule>()
                };
                WorkflowTriggers = new List<WorkflowTrigger>();
            }
        }
        else
        {
            WorkflowDefinition = new WorkflowDefinition
            {
                Stage = "Draft",
                Events = new Dictionary<string, List<WorkflowAction>>(),
                RouteRules = new List<RouteRule>(),
                AssignmentRules = new List<AssignmentRule>()
            };
            WorkflowTriggers = new List<WorkflowTrigger>();
        }

        SelectedWorkflowTrigger = WorkflowTriggers.FirstOrDefault();
        
        // Check for empty workflow or missing OnRender action
        CheckWorkflowConfiguration(workflowJson);
        
        StateHasChanged();
        
        await Task.CompletedTask;
    }

    private void CheckWorkflowConfiguration(string? workflowJson)
    {
        // Check if workflowJson is empty or null
        if (string.IsNullOrWhiteSpace(workflowJson))
        {
            ShowToast("No workflow configuration found. Please configure a workflow for this node.", HiggsToastType.Info);
            return;
        }

        // Check if OnLoad event exists and has OnRender action
        var onLoadTrigger = WorkflowTriggers.FirstOrDefault(t => t.Type == "OnLoad");
        if (onLoadTrigger != null)
        {
            var hasOnRenderAction = onLoadTrigger.Actions?.Any(a => 
                a.ActionType?.Equals("onrender", StringComparison.OrdinalIgnoreCase) == true) ?? false;
            
            if (!hasOnRenderAction)
            {
                ShowToast("OnLoad event exists but no OnRender action is configured. Add an OnRender action to render the page.", HiggsToastType.Warning);
            }
        }
    }

    private bool CheckWorkflowConfigurationForNode(string? workflowJson, NodeType nodeType)
    {
        // Check if workflowJson is empty or null
        if (string.IsNullOrWhiteSpace(workflowJson))
        {
            ShowToast($"No workflow configuration found for this {GetNodeTypeName(nodeType).ToLower()}. Configure a workflow to render dynamic fields.", HiggsToastType.Info);
            return false;
        }

        // Parse the workflow JSON to check for OnLoad event and OnRender action
        try
        {
            var options = new System.Text.Json.JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            };
            
            var tempWorkflowDef = System.Text.Json.JsonSerializer.Deserialize<WorkflowDefinition>(workflowJson, options);
            
            if (tempWorkflowDef?.Events != null && tempWorkflowDef.Events.TryGetValue("OnLoad", out var onLoadActions))
            {
                var hasOnRenderAction = onLoadActions?.Any(a => 
                    a.ActionType?.Equals("onrender", StringComparison.OrdinalIgnoreCase) == true) ?? false;
                
                if (!hasOnRenderAction)
                {
                    ShowToast("OnLoad event exists but no OnRender action is configured. Add an OnRender action to render dynamic fields in the inspector.", HiggsToastType.Warning);
                    return false;
                }
                
                return true;
            }
            else
            {
                ShowToast($"No OnLoad event configured for this {GetNodeTypeName(nodeType).ToLower()}. Add an OnLoad event with OnRender action to render dynamic fields.", HiggsToastType.Warning);
                return false;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"CheckWorkflowConfigurationForNode: Error parsing workflow JSON - {ex.Message}");
            ShowToast("Error parsing workflow configuration. Please check the workflow JSON format.", HiggsToastType.Error);
            return false;
        }
    }

    private void ShowToast(string message, HiggsToastType type)
    {
        WorkflowSaveMessage = message;
        ToastType = type;
        ShowWorkflowSaveSuccess = true;
        StateHasChanged();
    }

    private string? GetNodeWorkflowJson(string nodeId, NodeType nodeType)
    {
        var json = nodeType switch
        {
            NodeType.Product => Products.FirstOrDefault(p => p.Id == nodeId)?.WorkflowConfigJson,
            NodeType.Feature => SelectedProduct?.Features?.FirstOrDefault(f => f.Id == nodeId)?.WorkflowConfigJson,
            NodeType.Page => GetPage(nodeId)?.WorkflowConfigJson,
            NodeType.Section => GetSection(nodeId)?.WorkflowConfigJson,
            _ => null
        };
        
        return json;
    }

    private void SetNodeWorkflowJson(string nodeId, NodeType nodeType, string json)
    {
        switch (nodeType)
        {
            case NodeType.Product:
                var product = Products.FirstOrDefault(p => p.Id == nodeId);
                if (product != null) product.WorkflowConfigJson = json;
                break;
            case NodeType.Feature:
                var feature = SelectedProduct?.Features?.FirstOrDefault(f => f.Id == nodeId);
                if (feature != null) feature.WorkflowConfigJson = json;
                break;
            case NodeType.Page:
                var page = GetPage(nodeId);
                if (page != null) page.WorkflowConfigJson = json;
                break;
            case NodeType.Section:
                var section = GetSection(nodeId);
                if (section != null) section.WorkflowConfigJson = json;
                break;
        }
    }

    private HierarchyPage? GetPage(string pageId)
    {
        foreach (var feature in SelectedProduct?.Features ?? Enumerable.Empty<HierarchyFeature>())
        {
            var page = feature.Pages?.FirstOrDefault(p => p.Id == pageId);
            if (page != null) return page;
        }
        return null;
    }

    private HierarchySection? GetSection(string sectionId)
    {
        foreach (var feature in SelectedProduct?.Features ?? Enumerable.Empty<HierarchyFeature>())
        {
            foreach (var page in feature.Pages ?? Enumerable.Empty<HierarchyPage>())
            {
                var section = page.Sections?.FirstOrDefault(s => s.Id == sectionId);
                if (section != null)
                {
                    return section;
                }
            }
        }
        
        return null;
    }

    private string GetNodeTitle(string nodeId, NodeType nodeType)
    {
        return nodeType switch
        {
            NodeType.Product => Products.FirstOrDefault(p => p.Id == nodeId)?.Name ?? "Product",
            NodeType.Feature => SelectedProduct?.Features?.FirstOrDefault(f => f.Id == nodeId)?.FeatureName ?? "Feature",
            NodeType.Page => GetPage(nodeId)?.PageTitle ?? "Page",
            NodeType.Section => GetSection(nodeId)?.PageTitle ?? "Section",
            _ => "Node"
        };
    }

    private void CloseWorkflowPanel()
    {
        ShowWorkflowPanel = false;
        WorkflowContext = null;
        StateHasChanged();
    }

    private async void SaveWorkflowDefinition()
    {
        if (WorkflowContext == null) return;

        WorkflowDefinition.Events.Clear();
        foreach (var trigger in WorkflowTriggers)
        {
            WorkflowDefinition.Events[trigger.Type] = trigger.Actions;
        }

        var json = System.Text.Json.JsonSerializer.Serialize(WorkflowDefinition, 
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        
        SetNodeWorkflowJson(WorkflowContext.NodeId, WorkflowContext.NodeType, json);

        try
        {
            var nodeIdInt = int.Parse(WorkflowContext.NodeId);
            
            switch (WorkflowContext.NodeType)
            {
                case NodeType.Product:
                    var product = Products.FirstOrDefault(p => p.Id == WorkflowContext.NodeId);
                    if (product != null)
                    {
                        var productDto = new DoWhatta.Platform.DTO.Features.Products.Models.ProductResponse
                        {
                            Id = nodeIdInt,
                            Name = product.Name,
                            Code = product.Code,
                            WorkflowJson = json
                        };
                        
                        await PageWorkflowService.SaveProductWorkflowConfig(productDto, json);
                        Console.WriteLine($"? Product workflow saved successfully (ID: {nodeIdInt})");
                        ShowSuccessNotification($"Product workflow saved successfully");
                    }
                    break;
                    
                case NodeType.Feature:
                    var feature = SelectedProduct?.Features?.FirstOrDefault(f => f.Id == WorkflowContext.NodeId);
                    if (feature != null)
                    {
                        var featureDto = new DoWhatta.Platform.DTO.Features.ProductFeatures.Models.ProductFeatureResponse
                        {
                            Id = nodeIdInt,
                            FeatureName = feature.FeatureName,
                            FeatureCode = feature.FeatureCode,
                            ProductId = int.Parse(feature.ProductId),
                            WorkflowJson = json
                        };
                        
                        await PageWorkflowService.SaveFeatureWorkflowConfig(featureDto, json);
                        Console.WriteLine($"? Feature workflow saved successfully (ID: {nodeIdInt})");
                        ShowSuccessNotification($"Feature workflow saved successfully");
                    }
                    break;
                    
                case NodeType.Page:
                    var page = GetPage(WorkflowContext.NodeId);
                    if (page != null)
                    {
                        var pageDto = new FeaturePageResponse
                        {
                            Id = nodeIdInt,
                            PageTitle = page.PageTitle,
                            ProductFeatureId = int.Parse(page.FeatureId),
                            WorkflowJson = json
                        };
                        
                        await PageWorkflowService.SavePageWorkflowConfig(pageDto, json);
                        Console.WriteLine($"? Page workflow saved successfully (ID: {nodeIdInt})");
                        ShowSuccessNotification($"Page workflow saved successfully");
                    }
                    break;
                    
                case NodeType.Section:
                    var section = GetSection(WorkflowContext.NodeId);
                    if (section != null)
                    {
                        var sectionDto = new PageSectionsResponceDTO
                        {
                            PageSectionId = nodeIdInt,
                            PageTitle = section.PageTitle,
                            FeaturePageId = int.Parse(section.PageId),
                            WorkflowJson = json,
                            Fields = section.Fields?.Select(f => new Higgs.Blazor.Common.HiggsField
                            {
                                PageFieldId = int.TryParse(f.Id, out var fieldId) ? fieldId : 0,
                                PageSectionId = nodeIdInt,
                                DisplayName = f.FieldName,
                                FieldName = f.FieldName,
                                EntityFieldName = f.FieldName
                            }).ToList() ?? new List<Higgs.Blazor.Common.HiggsField>()
                        };
                        
                        await PageWorkflowService.SaveSectionWorkflowConfig(sectionDto, json);
                        Console.WriteLine($"? Section workflow saved successfully (ID: {nodeIdInt})");
                        ShowSuccessNotification($"Section workflow saved successfully");
                    }
                    break;
            }
            
            
            Console.WriteLine($"Workflow saved using PageWorkflowService with SaveWorkflowConfigHandler");
            
            foreach (var trigger in WorkflowTriggers)
            {
                trigger.IsExpanded = false;
            }
        }
        catch (ArgumentNullException ex)
        {
            Console.WriteLine($"? Validation error: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            ShowErrorNotification($"Validation error: {ex.Message}");
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"? Workflow save error: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            ShowErrorNotification($"Workflow save error: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"? Unexpected error saving workflow: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            ShowErrorNotification($"Error saving workflow: {ex.Message}");
        }

        StateHasChanged();
    }

    private async void ShowSuccessNotification(string message)
    {
        ToastType = HiggsToastType.Success;
        WorkflowSaveMessage = message;
        ShowWorkflowSaveSuccess = true;
        StateHasChanged();
        
        await Task.Delay(3000);
        ShowWorkflowSaveSuccess = false;
        StateHasChanged();
    }

    private async void ShowErrorNotification(string message)
    {
        ToastType = HiggsToastType.Error;
        WorkflowSaveMessage = message;
        ShowWorkflowSaveSuccess = true;
        StateHasChanged();
        
        await Task.Delay(5000);
        ShowWorkflowSaveSuccess = false;
        StateHasChanged();
    }

    #endregion
    
    #region Form Builder Management

    private async Task LoadFormBuilderForNode(string nodeId, NodeType nodeType)
    {
        FormBuilderContext = new FormBuilderNodeContext
        {
            NodeId = nodeId,
            NodeTitle = GetNodeTitle(nodeId, nodeType),
            NodeType = nodeType
        };

        if (nodeType == NodeType.Page)
        {
            var page = GetPage(nodeId);
            if (page != null)
            {
                CurrentFormPage = new FormPageDefinition
                {
                    Id = page.Id,
                    FeatureId = page.FeatureId,
                    PageTitle = page.PageTitle,
                    Sections = page.Sections?.Select(s => new FormSectionDefinition
                    {
                        Id = s.Id,
                        PageId = s.PageId,
                        SectionName = s.PageTitle,
                        Icon = "fe-layers",
                        DisplayOrder = s.DisplayOrder,
                        Fields = s.Fields?.Select(f => new FormFieldDefinition
                        {
                            Id = f.Id,
                            PageSectionId = f.PageSectionId,
                            FieldName = f.FieldName,
                            FieldType = f.FieldType,
                            DisplayOrder = f.DisplayOrder
                        }).ToList() ?? new List<FormFieldDefinition>()
                    }).ToList() ?? new List<FormSectionDefinition>()
                };
            }
        }
        else if (nodeType == NodeType.Section)
        {
            var section = GetSection(nodeId);
            if (section != null)
            {
                CurrentFormPage = new FormPageDefinition
                {
                    Id = section.PageId,
                    PageTitle = section.PageTitle,
                    Sections = new List<FormSectionDefinition>
                    {
                        new FormSectionDefinition
                        {
                            Id = section.Id,
                            PageId = section.PageId,
                            SectionName = section.PageTitle,
                            Icon = "fe-layers",
                            DisplayOrder = section.DisplayOrder,
                            Fields = section.Fields?.Select(f => new FormFieldDefinition
                            {
                                Id = f.Id,
                                PageSectionId = f.PageSectionId,
                                FieldName = f.FieldName,
                                FieldType = f.FieldType,
                                DisplayOrder = f.DisplayOrder
                            }).ToList() ?? new List<FormFieldDefinition>()
                        }
                    }
                };
            }
        }

        if (CurrentFormPage == null)
        {
            CurrentFormPage = new FormPageDefinition
            {
                Id = nodeId,
                PageTitle = GetNodeTitle(nodeId, nodeType),
                Sections = new List<FormSectionDefinition>()
            };
        }

        InitializeFormFieldTemplates();
        await Task.CompletedTask;
    }

    private void InitializeFormFieldTemplates()
    {
        FormFieldTemplates = new List<FormFieldTemplate>
        {
            new() { Type = "Text", Label = "Text", Description = "Single-line text", Icon = "fe-type", Category = "Basic" },
            new() { Type = "Number", Label = "Number", Description = "Numeric input", Icon = "fe-hash", Category = "Basic" },
            new() { Type = "Email", Label = "Email", Description = "Email address", Icon = "fe-at-sign", Category = "Basic" },
            new() { Type = "Phone", Label = "Phone", Description = "Phone number", Icon = "fe-phone", Category = "Basic" },
            new() { Type = "Textarea", Label = "Textarea", Description = "Multi-line text", Icon = "fe-align-left", Category = "Basic" },
            new() { Type = "Date", Label = "Date", Description = "Date picker", Icon = "fe-calendar", Category = "Basic" },
            new() { Type = "Checkbox", Label = "Checkbox", Description = "Single checkbox", Icon = "fe-check-square", Category = "Basic" },
            new() { Type = "Select", Label = "Select", Description = "Dropdown", Icon = "fe-list", Category = "Basic" }
        };
        
        FormSectionTemplates = new List<FormSectionTemplate>
        {
            new() { Name = "Personal Information", Icon = "fe-user", LayoutStyle = "Two Column", Description = "Name, contact, and basic details" },
            new() { Name = "Address Details", Icon = "fe-map-pin", LayoutStyle = "Single", Description = "Street, city, state, zip" },
            new() { Name = "Employment Information", Icon = "fe-briefcase", LayoutStyle = "Two Column", Description = "Job title, department, manager" },
            new() { Name = "Financial Details", Icon = "fe-dollar-sign", LayoutStyle = "Two Column", Description = "Salary, bank info, payment" },
            new() { Name = "Documents", Icon = "fe-file-text", LayoutStyle = "Single", Description = "Attachments and file uploads" },
            new() { Name = "Custom Section", Icon = "fe-layers", LayoutStyle = "Single", Description = "Create a new custom section" }
        };
    }

    private void CloseFormBuilderPanel()
    {
        ShowFormBuilderPanel = false;
        FormBuilderContext = null;
        CurrentFormPage = null;
        StateHasChanged();
    }

    private void ShowAddFormSectionDialog()
    {
        ShowFormSectionPanel = true;
        FormSectionTabActive = "template";
        NewFormSectionName = "";
        NewFormSectionIcon = "fe-layers";
        NewFormSectionLayoutStyle = "Single";
        StateHasChanged();
    }
    
    private void AddFormSectionFromTemplate(FormSectionTemplate template)
    {
        if (CurrentFormPage == null) return;

        var newSection = new FormSectionDefinition
        {
            Id = Guid.NewGuid().ToString(),
            PageId = CurrentFormPage.Id,
            SectionName = template.Name,
            Icon = template.Icon,
            LayoutStyle = template.LayoutStyle,
            DisplayOrder = CurrentFormPage.Sections.Count,
            Fields = new List<FormFieldDefinition>()
        };

        CurrentFormPage.Sections.Add(newSection);
        ShowFormSectionPanel = false;
        StateHasChanged();
    }
    
    private void AddCustomFormSection()
    {
        if (string.IsNullOrWhiteSpace(NewFormSectionName) || CurrentFormPage == null) return;

        var newSection = new FormSectionDefinition
        {
            Id = Guid.NewGuid().ToString(),
            PageId = CurrentFormPage.Id,
            SectionName = NewFormSectionName,
            Icon = NewFormSectionIcon,
            LayoutStyle = NewFormSectionLayoutStyle,
            DisplayOrder = CurrentFormPage.Sections.Count,
            Fields = new List<FormFieldDefinition>()
        };

        CurrentFormPage.Sections.Add(newSection);
        ShowFormSectionPanel = false;
        StateHasChanged();
    }
    
    private Task HandleFormSectionTabChanged(string tab)
    {
        ActiveFormSectionTab = tab;
        StateHasChanged();
        return Task.CompletedTask;
    }

    private Task HandleFormSectionPanelCollapseChanged(bool collapsed)
    {
        ShowFormSectionPanel = !collapsed;
        StateHasChanged();
        return Task.CompletedTask;
    }

    private Task HandleFormSectionPanelPinChanged(bool pinned)
    {
        ShowFormSectionPanel = false;
        StateHasChanged();
        return Task.CompletedTask;
    }

    private void HandleFormSectionClick(FormSectionDefinition section)
    {
        SelectedFormSection = section;
        SelectedFormField = null;
        StateHasChanged();
    }

    private void HandleFormSectionVisibilityToggle(FormSectionDefinition section)
    {
        section.Enabled = !section.Enabled;
        StateHasChanged();
    }

    private void HandleFormSectionMoveUp(FormSectionDefinition section)
    {
        if (CurrentFormPage == null) return;
        var index = CurrentFormPage.Sections.IndexOf(section);
        if (index > 0)
        {
            CurrentFormPage.Sections.RemoveAt(index);
            CurrentFormPage.Sections.Insert(index - 1, section);
            ReorderFormSections();
            StateHasChanged();
        }
    }

    private void HandleFormSectionMoveDown(FormSectionDefinition section)
    {
        if (CurrentFormPage == null) return;
        var index = CurrentFormPage.Sections.IndexOf(section);
        if (index < CurrentFormPage.Sections.Count - 1)
        {
            CurrentFormPage.Sections.RemoveAt(index);
            CurrentFormPage.Sections.Insert(index + 1, section);
            ReorderFormSections();
            StateHasChanged();
        }
    }

    private void HandleFormSectionCollapseToggle(FormSectionDefinition section)
    {
        section.Collapsed = !section.Collapsed;
        StateHasChanged();
    }

    private void HandleFormSectionDelete(FormSectionDefinition section)
    {
        if (CurrentFormPage == null) return;
        if (int.TryParse(section.Id, out var removedSection)) RemovedFormSections.Add(removedSection);
        CurrentFormPage.Sections.Remove(section);
        if (SelectedFormSection == section)
        {
            SelectedFormSection = null;
        }
        StateHasChanged();
    }

    private void HandleAddFormField(FormSectionDefinition section)
    {
        SelectedFormSection = section;
        StateHasChanged();
    }

    private void HandleFormFieldClick(FormFieldDefinition field)
    {
        SelectedFormField = field;
        SelectedFormSection = CurrentFormPage?.Sections.FirstOrDefault(s => s.Id == field.PageSectionId);
        OpenProperties(field.Id, string.IsNullOrWhiteSpace(field.Label) ? field.FieldName : field.Label, NodeType.Field);
        StateHasChanged();
    }

    private void HandleFormFieldVisibilityToggle(FormFieldDefinition field)
    {
        field.Enabled = !field.Enabled;
        StateHasChanged();
    }

    private void HandleFormFieldMoveUp(FormFieldDefinition field)
    {
        var section = CurrentFormPage?.Sections.FirstOrDefault(s => s.Id == field.PageSectionId);
        if (section == null) return;
        var index = section.Fields.IndexOf(field);
        if (index > 0)
        {
            section.Fields.RemoveAt(index);
            section.Fields.Insert(index - 1, field);
            ReorderFormFields(section);
            StateHasChanged();
        }
    }

    private void HandleFormFieldMoveDown(FormFieldDefinition field)
    {
        var section = CurrentFormPage?.Sections.FirstOrDefault(s => s.Id == field.PageSectionId);
        if (section == null) return;
        var index = section.Fields.IndexOf(field);
        if (index < section.Fields.Count - 1)
        {
            section.Fields.RemoveAt(index);
            section.Fields.Insert(index + 1, field);
            ReorderFormFields(section);
            StateHasChanged();
        }
    }

    private void HandleFormFieldDelete(FormFieldDefinition field)
    {
        var section = CurrentFormPage?.Sections.FirstOrDefault(s => s.Id == field.PageSectionId);
        if (section != null)
        {
            if (int.TryParse(field.Id, out var removedField)) RemovedFormFields.Add(removedField);
            section.Fields.Remove(field);
            if (SelectedFormField == field)
            {
                SelectedFormField = null;
            }
            StateHasChanged();
        }
    }

    private async Task HandleFieldTemplateClick(FormFieldTemplate template)
    {
        if (SelectedFormSection == null)
        {
            if (CurrentFormPage?.Sections.Any() == true)
            {
                SelectedFormSection = CurrentFormPage.Sections.First();
            }
            else
            {
                return;
            }
        }

        var newField = new FormFieldDefinition
        {
            Id = Guid.NewGuid().ToString(),
            PageSectionId = SelectedFormSection.Id,
            FieldName = $"New {template.Label}",
            Label = $"New {template.Label}",
            FieldType = template.Type,
            DisplayOrder = SelectedFormSection.Fields.Count,
            Enabled = true,
            Required = false,
            ReadOnly = false
        };

        SelectedFormSection.Fields.Add(newField);
        SelectedFormField = newField;
        
        StateHasChanged();
        await Task.CompletedTask;
    }

    private void ReorderFormSections()
    {
        if (CurrentFormPage == null) return;
        for (int i = 0; i < CurrentFormPage.Sections.Count; i++)
        {
            CurrentFormPage.Sections[i].DisplayOrder = i;
        }
    }

    private void ReorderFormFields(FormSectionDefinition section)
    {
        for (int i = 0; i < section.Fields.Count; i++)
        {
            section.Fields[i].DisplayOrder = i;
        }
    }

    // Rows removed in the Form Builder since it was opened. They are deleted (soft delete) when the form is saved.
    private readonly List<int> RemovedFormSections = new();
    private readonly List<int> RemovedFormFields = new();

    // The properties panel (page, section and field settings), saved through the Platform API.
    private bool ShowProps;
    private PropertyKind PropsKind;
    private int PropsId, PropsParentId;
    private string PropsTitle = "";

    /// <summary>Opens the settings panel for a saved page, section or field. False when the item has no saved id yet.</summary>
    private bool OpenProperties(string rawId, string title, NodeType type)
    {
        if (!int.TryParse(rawId, out var id)) return false;
        string? parent = type switch
        {
            NodeType.Page => GetPage(rawId)?.FeatureId,
            NodeType.Section => GetSection(rawId)?.PageId,
            _ => SelectedProduct?.Features?.SelectMany(f => f.Pages ?? new()).SelectMany(p => p.Sections ?? new())
                    .SelectMany(s => s.Fields ?? new()).FirstOrDefault(f => f.Id == rawId)?.PageSectionId
        };
        if (!int.TryParse(parent, out var parentId)) return false;
        PropsKind = type switch { NodeType.Page => PropertyKind.Page, NodeType.Section => PropertyKind.Section, _ => PropertyKind.Field };
        PropsId = id; PropsParentId = parentId; PropsTitle = title; ShowProps = true;
        StateHasChanged();
        return true;
    }

    private async Task OnPropertiesSaved()
    {
        if (SelectedProduct == null) return;
        var formWasOpen = ShowFormBuilderPanel && FormBuilderContext != null;
        var ctx = FormBuilderContext;
        await LoadProductHierarchy(SelectedProduct);
        ExpandedNodes.Add(CreatePrefixedId(NodeType.Product, SelectedProduct.Name, SelectedProduct.Id));
        if (formWasOpen && ctx != null) await LoadFormBuilderForNode(ctx.NodeId, ctx.NodeType);
        ShowToast($"{PropsKind} settings saved to the draft.", HiggsToastType.Success);
        StateHasChanged();
    }

    /// <summary>Saves what the Form Builder changed (order, visibility, removals) through the Platform API.</summary>
    private async Task SaveFormBuilderData()
    {
        if (FormBuilderContext == null || CurrentFormPage == null) return;
        var problems = new List<string>();
        var changed = 0;

        foreach (var id in RemovedFormFields.ToList())
        {
            var r = await PropsClient.DeleteAsync(PropertyKind.Field, id);
            if (r.Ok) { RemovedFormFields.Remove(id); changed++; } else problems.Add(r.Error ?? "A field could not be removed.");
        }
        foreach (var id in RemovedFormSections.ToList())
        {
            var r = await PropsClient.DeleteAsync(PropertyKind.Section, id);
            if (r.Ok) { RemovedFormSections.Remove(id); changed++; } else problems.Add(r.Error ?? "A section could not be removed.");
        }

        if (int.TryParse(CurrentFormPage.Id, out var pageId) && FormBuilderContext.NodeType == NodeType.Page)
        {
            var (rows, error) = await PropsClient.ListAsync(PropertyKind.Section, pageId);
            if (rows == null) problems.Add(error ?? "Sections could not be read.");
            else
                foreach (var s in CurrentFormPage.Sections)
                    if (int.TryParse(s.Id, out var sid) && rows.OfType<System.Text.Json.Nodes.JsonObject>().FirstOrDefault(o => (int?)o["id"] == sid) is { } row
                        && (int?)row["displayOrder"] != s.DisplayOrder)
                    {
                        row["displayOrder"] = s.DisplayOrder;
                        var r = await PropsClient.SaveAsync(PropertyKind.Section, row);
                        if (r.Ok) changed++; else problems.Add(r.Error ?? "A section could not be saved.");
                    }
        }

        foreach (var s in CurrentFormPage.Sections)
        {
            if (!int.TryParse(s.Id, out var sectionId)) continue;
            var (rows, error) = await PropsClient.ListAsync(PropertyKind.Field, sectionId);
            if (rows == null) { problems.Add(error ?? "Fields could not be read."); continue; }
            foreach (var f in s.Fields)
            {
                if (!int.TryParse(f.Id, out var fid)) continue;
                if (rows.OfType<System.Text.Json.Nodes.JsonObject>().FirstOrDefault(o => (int?)o["id"] == fid) is not { } row) continue;
                var visible = row["isVisible"] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<bool>(out var b) ? b : true;
                if ((int?)row["displayOrder"] == f.DisplayOrder && visible == f.Enabled) continue;
                row["displayOrder"] = f.DisplayOrder;
                row["isVisible"] = f.Enabled;
                var r = await PropsClient.SaveAsync(PropertyKind.Field, row);
                if (r.Ok) changed++; else problems.Add(r.Error ?? "A field could not be saved.");
            }
        }

        if (SelectedProduct != null) await LoadProductHierarchy(SelectedProduct);
        ShowToast(problems.Count > 0 ? "Some changes were not saved: " + problems[0]
                : changed == 0 ? "Nothing to save. The form is already up to date."
                : $"Form saved to the draft ({changed} change{(changed == 1 ? "" : "s")}).",
            problems.Count > 0 ? HiggsToastType.Error : HiggsToastType.Success);
        StateHasChanged();
    }

    #endregion
    private string GetCurrentPageType()
    {
        var uri = new Uri(Navigation.Uri);
        var path = uri.AbsolutePath.ToLowerInvariant();

        if (path == "/builder" || path == "/builder/")
            return "create";
        
        if (path == "/builder/create")
            return "create";
        if (path == "/builder/workflow")
            return "workflow";
        if (path == "/builder/forms")
            return "forms";
        if (path == "/builder/widgets")
            return "widgets";
        
        return "create";
    }

    partial void UpdateBreadcrumb();

    private void ShowWorkflowTriggerSelection()
    {
    }

    private void ShowWorkflowActionSelection()
    {
    }

    private void SelectTriggerAndAddWorkflowAction(WorkflowTrigger trigger)
    {
    }

    private void EditWorkflowAction(WorkflowAction action)
    {
    }

    private void DeleteWorkflowRouteRule(RouteRule rule)
    {
        WorkflowDefinition.RouteRules.Remove(rule);
        StateHasChanged();
    }

    private void DeleteWorkflowAssignmentRule(AssignmentRule rule)
    {
        WorkflowDefinition.AssignmentRules.Remove(rule);
        StateHasChanged();
    }

    private void AddWorkflowRouteRule()
    {
    }

    private void AddWorkflowAssignmentRule()
    {
    }
}
