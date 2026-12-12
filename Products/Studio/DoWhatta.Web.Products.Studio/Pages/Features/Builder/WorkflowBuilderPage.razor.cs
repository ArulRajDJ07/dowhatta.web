using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Web.Products.Studio.Models;
using DoWhatta.Web.Platform.Service.Entitlement;
using Higgs.Blazor.Foundation.Services;
using Higgs.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using System.Text.Json;
using NavManager = Microsoft.AspNetCore.Components.NavigationManager;
using DoWhatta.Web.Products.Studio.Services;

namespace DoWhatta.Web.Products.Studio.Pages.Features.Builder;

public partial class WorkflowBuilderPage : ComponentBase, IDisposable
{
    #region Constants
    
    private const string TabJsonPreview = "JSON Preview";
    private const string TabAddEvent = "Add Event";
    private const string TabAddAction = "Add Action";
    private const string TriggerTabExisting = "existing";
    private const string DefaultActionMethod = "GET";
    private const string DefaultActionMode = "internal";
    private const int TaskDelayShort = 50;
    private const int TaskDelayMedium = 100;
    private const int TaskDelayLong = 300;
    private const int TaskDelayError = 500;
    
    #endregion

    #region Injected Services
    
    [Inject] private LayoutManagerService LayoutManager { get; set; } = default!;
    [Inject] private NavManager NavigationManager { get; set; } = default!;
    [Inject] private DoWhatta.Web.Platform.Service.Product.IProductContext ProductContext { get; set; } = default!;
    
    #endregion

    #region Parameters
    
    [Parameter] public string? ProductId { get; set; }
    
    #endregion

    #region State - Product Management
    
    private List<HierarchyProduct> Products { get; set; } = new();
    private string? SelectedProductId { get; set; }
    private HierarchyProduct? SelectedProduct => Products.FirstOrDefault(p => p.Id == SelectedProductId);
    
    #endregion

    #region State - UI Panels
    
    private bool IsProductPanelCollapsed { get; set; } = false;
    private bool IsProductPanelPinned { get; set; } = true;
    private bool IsJsonPanelCollapsed { get; set; } = false;
    private bool IsJsonPanelPinned { get; set; } = true;
    
    #endregion

    #region State - Workflow
    
    private WorkflowDefinition WorkflowDefinition { get; set; } = new();
    private List<WorkflowTrigger> Triggers { get; set; } = new();
    private WorkflowTrigger? SelectedTrigger { get; set; }
    
    #endregion

    #region State - Tabs and Active States
    
    private string? ActiveMenuNodeId { get; set; }
    private List<string> JsonInspectorTabs { get; } = new() { TabJsonPreview, TabAddEvent, TabAddAction };
    private string ActiveJsonTab { get; set; } = TabJsonPreview;
    private List<string> ActionPanelTabs { get; } = new() { TabAddEvent, TabAddAction };
    private string ActiveActionTab { get; set; } = TabAddEvent;
    private string TriggerTabActive { get; set; } = TriggerTabExisting;
    
    #endregion

    #region State - Dialog Visibility
    
    private bool IsInitialPageLoading { get; set; } = true;
    private bool ShowBuilder { get; set; } = false;
    private bool ShowActionPanel { get; set; } = false;
    private bool ShowActionEditDialog { get; set; } = false;
    private bool ShowRouteRuleDialog { get; set; } = false;
    private bool ShowAssignmentRuleDialog { get; set; } = false;
    
    #endregion

    #region State - Action Editing (Fields for Razor binding)
    
    private WorkflowAction? EditingAction { get; set; }
    private string ActionSearchQuery { get; set; } = "";
    private string ActionParametersJson { get; set; } = "";
    private string ActionMethod { get; set; } = DefaultActionMethod;
    private string ActionUrl { get; set; } = "";
    private string ActionResultKey { get; set; } = "";
    private string ActionTarget { get; set; } = "";
    private string ActionValue { get; set; } = "";
    private string ActionMessage { get; set; } = "";
    private string ActionMode { get; set; } = DefaultActionMode;
    private string ActionUse { get; set; } = "";
    private string ActionPayloadSource { get; set; } = "";
    private List<UrlParameter> UrlParameters { get; set; } = new();
    
    private class UrlParameter
    {
        public string Key { get; set; } = "";
        public string Value { get; set; } = "";
    }
    
    #endregion

    #region State - Rule Creation
    
    private string NewTriggerName { get; set; } = "";
    private string NewTriggerDescription { get; set; } = "";
    private string NewRouteRuleWhen { get; set; } = "";
    private string NewRouteRuleStage { get; set; } = "";
    private string NewAssignmentRuleWhen { get; set; } = "";
    private string NewAssignmentRuleAssignTo { get; set; } = "";
    
    #endregion

    #region Static Data - Templates
    
    private static readonly List<TriggerTemplate> TriggerTemplates = new()
    {
        new() { Name = "On Load", Type = "OnLoad", Description = "When page is initialized", Icon = "fe-zap" },
        new() { Name = "On Save", Type = "OnSave", Description = "Runs when page is saved", Icon = "fe-save" },
        new() { Name = "On Field Change", Type = "OnFieldChange", Description = "React to field value changes", Icon = "fe-edit" },
        new() { Name = "On Stage Change", Type = "OnStageChange", Description = "When stage changes", Icon = "fe-git-branch" },
        new() { Name = "On Timer", Type = "OnTimer", Description = "Trigger after a delay", Icon = "fe-clock" }
    };

    private static readonly List<ActionTemplate> ActionTemplates = new()
    {
        new() { ActionType = "callApi", Label = "Call API", Description = "Make HTTP request to an API", Icon = "fe-database", Category = "Data", RequiredParameters = new() { "mode", "method", "url" } },
        new() { ActionType = "saveworkflowconfig", Label = "Save Workflow Config", Description = "Workflow Configuration", Icon = "fe-code", Category = "Workflow", RequiredParameters = new() { "mode", "method", "url" } },
        new() { ActionType = "getValue", Label = "Get Value", Description = "Get a value from a field or variable", Icon = "fe-file-text", Category = "Data", RequiredParameters = new() { "source", "target" } },
        new() { ActionType = "setValue", Label = "Set Value", Description = "Set a field value", Icon = "fe-edit-2", Category = "Data", RequiredParameters = new() { "target", "value" } },
        new() { ActionType = "showMessage", Label = "Show Message", Description = "Display a message to user", Icon = "fe-message-circle", Category = "UI", RequiredParameters = new() { "value" } },
        new() { ActionType = "validatePage", Label = "Validate Page", Description = "Validate all form fields", Icon = "fe-check-circle", Category = "Validation" },
        new() { ActionType = "Save", Label = "Save", Description = "Save the current form data", Icon = "fe-save", Category = "Data" },
        new() { ActionType = "evaluateRouting", Label = "Evaluate Routing", Description = "Evaluate route rules and navigate", Icon = "fe-git-branch", Category = "Navigation" }
    };

    private IEnumerable<ActionTemplate> FilteredActionTemplates =>
        string.IsNullOrWhiteSpace(ActionSearchQuery)
            ? ActionTemplates
            : ActionTemplates.Where(a =>
                a.Label.Contains(ActionSearchQuery, StringComparison.OrdinalIgnoreCase) ||
                a.Description.Contains(ActionSearchQuery, StringComparison.OrdinalIgnoreCase));
    
    #endregion

    #region Lifecycle Methods
    
    protected override void OnInitialized()
    {
        ShowBuilder = true;
        NavigationManager.LocationChanged += OnLocationChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        await Task.Delay(TaskDelayMedium);

        try
        {
            await LoadProductsFromAPI();
            await Task.Delay(TaskDelayLong);

            if (!string.IsNullOrEmpty(ProductId) && Products.Any())
            {
                var product = Products.FirstOrDefault(p => p.Id == ProductId);
                if (product != null)
                {
                    await SelectProduct(product);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in OnAfterRenderAsync: {ex.Message}");
            await Task.Delay(TaskDelayError);
        }
        finally
        {
            UpdateBreadcrumb();
            IsInitialPageLoading = false;
            StateHasChanged();
        }
    }

    public void Dispose()
    {
        LayoutManager.ClearBreadcrumb();
        NavigationManager.LocationChanged -= OnLocationChanged;
    }
    
    #endregion

    #region Event Handlers
    
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        StateHasChanged();
        UpdateBreadcrumb();
    }
    
    #endregion

    #region Product Management
    
    private async Task LoadProductsFromAPI()
    {
        try
        {
            await Task.Delay(TaskDelayMedium);
            var apiProducts = await LicenseService.GetAllProductbyOrganization(ProductContext.OrganizationId > 0 ? ProductContext.OrganizationId : 1);
            await Task.Delay(TaskDelayMedium);

            if (apiProducts == null || !apiProducts.Any())
            {
                Products = new List<HierarchyProduct>();
                return;
            }

            var productsList = new List<HierarchyProduct>();

            foreach (var product in apiProducts)
            {
                try
                {
                    productsList.Add(new HierarchyProduct
                    {
                        Id = product.Id.ToString(),
                        Name = product.Name,
                        Code = product.Code ?? string.Empty,
                        ProductType = 0,
                        WorkflowConfigJson = product.WorkflowJson,
                        Features = new List<HierarchyFeature>()
                    });

                    await Task.Delay(TaskDelayShort);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error loading product {product.Id}: {ex.Message}");
                }
            }

            Products = productsList;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading products: {ex.Message}");
            Products = new List<HierarchyProduct>();
        }
    }

    private async Task SelectProduct(HierarchyProduct product)
    {
        SelectedProductId = product.Id;
        ActiveMenuNodeId = null;
        UpdateBreadcrumb();
        await LoadWorkflowForProduct(product.Id);
        StateHasChanged();
    }

    private async Task LoadWorkflowForProduct(string productId)
    {
        await Task.Delay(TaskDelayMedium);
        
        var product = Products.FirstOrDefault(p => p.Id == productId);
        var workflowJson = product?.WorkflowConfigJson;
        
        WorkflowDefinition = WorkflowJsonHelper.DeserializeWorkflow(workflowJson);
        Triggers = WorkflowJsonHelper.ConvertEventsToTriggers(
            WorkflowDefinition, 
            TriggerTemplates.Cast<Models.TriggerTemplate>().ToList());

        SelectedTrigger = null;
        StateHasChanged();
    }
    
    #endregion

    #region Trigger Management

    private void ShowTriggerSelectionPanel()
    {
        ActiveActionTab = TabAddEvent;
        ShowActionPanel = true;
        TriggerTabActive = TriggerTabExisting;
        NewTriggerName = "";
        NewTriggerDescription = "";
        StateHasChanged();
    }

    private void HideTriggerSelectionPanel()
    {
        ShowActionPanel = false;
        StateHasChanged();
    }

    private void AddTriggerFromTemplate(TriggerTemplate template)
    {
        var trigger = CreateTrigger(template.Name, template.Type, template.Description, template.Icon);
        AddTriggerToWorkflow(trigger);
    }

    private void AddCustomTrigger()
    {
        if (string.IsNullOrWhiteSpace(NewTriggerName)) return;

        var trigger = CreateTrigger(
            NewTriggerName, 
            NewTriggerName.Replace(" ", ""), 
            NewTriggerDescription, 
            "fe-zap");
        
        AddTriggerToWorkflow(trigger);
    }

    private WorkflowTrigger CreateTrigger(string name, string type, string description, string icon)
    {
        return new WorkflowTrigger
        {
            Id = Guid.NewGuid().ToString(),
            Name = name,
            Type = type,
            Description = description,
            Icon = icon,
            Actions = new List<WorkflowAction>(),
            IsExpanded = false
        };
    }

    private void AddTriggerToWorkflow(WorkflowTrigger trigger)
    {
        Triggers.Add(trigger);
        WorkflowDefinition.Events[trigger.Type] = new List<WorkflowAction>();
        SelectTrigger(trigger);
        HideTriggerSelectionPanel();
        StateHasChanged();
    }

    private void SelectTrigger(WorkflowTrigger trigger)
    {
        SelectedTrigger = trigger;
        StateHasChanged();
    }

    private void ToggleTriggerExpand(WorkflowTrigger trigger)
    {
        trigger.IsExpanded = !trigger.IsExpanded;
        StateHasChanged();
    }

    private void ShowTriggerMenu(WorkflowTrigger trigger)
    {
        // Implement context menu for trigger
    }

    #endregion

    #region Action Management

    private void AddAction()
    {
        if (SelectedTrigger == null) return;
        ShowActionSelectionPanel();
    }

    private void ShowActionSelectionPanel()
    {
        ActiveActionTab = TabAddAction;
        ShowActionPanel = true;
        ActionSearchQuery = "";
        StateHasChanged();
    }

    private void HideActionSelectionPanel()
    {
        ShowActionPanel = false;
        StateHasChanged();
    }

    private void AddActionFromTemplate(ActionTemplate template)
    {
        if (SelectedTrigger == null) return;

        var action = CreateActionFromTemplate(template);
        AddActionToTrigger(action);
        EditAction(action);
    }

    private WorkflowAction CreateActionFromTemplate(ActionTemplate template)
    {
        var action = new WorkflowAction
        {
            Id = Guid.NewGuid().ToString(),
            ActionType = template.ActionType,
            Parameters = new Dictionary<string, object>()
        };

        foreach (var param in template.RequiredParameters)
        {
            action.Parameters[param] = "";
        }

        return action;
    }

    private void AddActionToTrigger(WorkflowAction action)
    {
        if (SelectedTrigger == null) return;

        SelectedTrigger.Actions.Add(action);
        
        if (WorkflowDefinition.Events.ContainsKey(SelectedTrigger.Type))
        {
            WorkflowDefinition.Events[SelectedTrigger.Type].Add(action);
        }

        HideActionSelectionPanel();
        StateHasChanged();
    }

    private void EditAction(WorkflowAction action)
    {
        EditingAction = action;
        LoadActionParametersIntoFields(action);
        ShowActionEditDialog = true;
    }

    private void LoadActionParametersIntoFields(WorkflowAction action)
    {
        switch (action.ActionType)
        {
            case "callApi":
            case "saveworkflowconfig":
                LoadApiActionParameters(action);
                break;
                
            case "getValue":
                LoadGetValueParameters(action);
                break;
                
            case "setValue":
                LoadSetValueParameters(action);
                break;
                
            case "showMessage":
                LoadShowMessageParameters(action);
                break;
                
            default:
                LoadGenericParameters(action);
                break;
        }
    }

    private void LoadApiActionParameters(WorkflowAction action)
    {
        ActionMode = GetActionParameter(action, "mode", DefaultActionMode);
        ActionMethod = GetActionParameter(action, "method", DefaultActionMethod);
        ActionUrl = GetActionParameter(action, "url");
        ActionUse = GetActionParameter(action, "use");
        ActionPayloadSource = GetActionParameter(action, "payloadSource");
        
        LoadUrlParameters(action);
        LoadAdvancedParameters(action);
    }

    private void LoadUrlParameters(WorkflowAction action)
    {
        UrlParameters = new List<UrlParameter>();
        
        if (!action.Parameters.TryGetValue("parameters", out var parametersObj)) return;

        try
        {
            var parametersJson = JsonSerializer.Serialize(parametersObj);
            var parametersDict = JsonSerializer.Deserialize<Dictionary<string, object>>(parametersJson);
            
            if (parametersDict != null)
            {
                foreach (var kvp in parametersDict)
                {
                    UrlParameters.Add(new UrlParameter { Key = kvp.Key, Value = kvp.Value?.ToString() ?? "" });
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading parameters: {ex.Message}");
        }
    }

    private void LoadAdvancedParameters(WorkflowAction action)
    {
        var excludedKeys = new HashSet<string> { "mode", "method", "url", "use", "payloadSource", "resultKey", "parameters" };
        var advancedParams = action.Parameters
            .Where(kvp => !excludedKeys.Contains(kvp.Key))
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

        ActionParametersJson = advancedParams.Count > 0 
            ? JsonSerializer.Serialize(advancedParams, new JsonSerializerOptions { WriteIndented = true })
            : "";
    }

    private void LoadGetValueParameters(WorkflowAction action)
    {
        ActionTarget = GetActionParameter(action, "target");
        ActionValue = GetActionParameter(action, "source");
        ActionParametersJson = "";
    }

    private void LoadSetValueParameters(WorkflowAction action)
    {
        ActionTarget = GetActionParameter(action, "target");
        ActionValue = GetActionParameter(action, "value");
        ActionParametersJson = "";
    }

    private void LoadShowMessageParameters(WorkflowAction action)
    {
        ActionMessage = GetActionParameter(action, "value");
        ActionParametersJson = "";
    }

    private void LoadGenericParameters(WorkflowAction action)
    {
        ActionParametersJson = JsonSerializer.Serialize(action.Parameters, new JsonSerializerOptions { WriteIndented = true });
    }

    private void CloseActionEditDialog()
    {
        ShowActionEditDialog = false;
        ResetActionEditFields();
    }

    private void ResetActionEditFields()
    {
        EditingAction = null;
        ActionSearchQuery = "";
        ActionParametersJson = "";
        ActionMethod = DefaultActionMethod;
        ActionUrl = "";
        ActionResultKey = "";
        ActionTarget = "";
        ActionValue = "";
        ActionMessage = "";
        ActionMode = DefaultActionMode;
        ActionUse = "";
        ActionPayloadSource = "";
        UrlParameters = new List<UrlParameter>();
    }

    private void SaveActionEdit()
    {
        if (EditingAction == null) return;
        
        try
        {
            SaveActionParametersFromFields(EditingAction);
            CloseActionEditDialog();
            StateHasChanged();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving action: {ex.Message}");
        }
    }

    private void SaveActionParametersFromFields(WorkflowAction action)
    {
        switch (action.ActionType)
        {
            case "callApi":
            case "saveworkflowconfig":
                SaveApiActionParameters(action);
                break;
                
            case "getValue":
                SaveGetValueParameters(action);
                break;
                
            case "setValue":
                SaveSetValueParameters(action);
                break;
                
            case "showMessage":
                SaveShowMessageParameters(action);
                break;
                
            default:
                SaveGenericParameters(action);
                break;
        }
    }

    private void SaveApiActionParameters(WorkflowAction action)
    {
        action.Parameters["mode"] = ActionMode;
        action.Parameters["method"] = ActionMethod;
        action.Parameters["url"] = ActionUrl;
        
        SetOptionalParameter(action, "use", ActionUse);
        SetOptionalParameter(action, "payloadSource", ActionPayloadSource);
        
        SaveUrlParametersToAction(action);
        MergeAdvancedParameters(action);
        CleanupEmptyOptionalParameters(action);
    }

    private void SaveUrlParametersToAction(WorkflowAction action)
    {
        var validParameters = UrlParameters
            .Where(p => !string.IsNullOrWhiteSpace(p.Key))
            .ToDictionary(p => p.Key, p => (object)p.Value);

        if (validParameters.Any())
        {
            action.Parameters["parameters"] = validParameters;
        }
        else
        {
            action.Parameters.Remove("parameters");
        }
    }

    private void MergeAdvancedParameters(WorkflowAction action)
    {
        if (string.IsNullOrWhiteSpace(ActionParametersJson)) return;

        try
        {
            var jsonParams = JsonSerializer.Deserialize<Dictionary<string, object>>(ActionParametersJson);
            if (jsonParams == null) return;

            var excludedKeys = new HashSet<string> { "mode", "method", "url", "use", "payloadSource", "parameters" };
            foreach (var kvp in jsonParams.Where(kvp => !excludedKeys.Contains(kvp.Key)))
            {
                action.Parameters[kvp.Key] = kvp.Value;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing advanced parameters: {ex.Message}");
        }
    }

    private void CleanupEmptyOptionalParameters(WorkflowAction action)
    {
        if (string.IsNullOrEmpty(ActionUse))
            action.Parameters.Remove("use");
        if (string.IsNullOrEmpty(ActionPayloadSource))
            action.Parameters.Remove("payloadSource");
    }

    private void SaveGetValueParameters(WorkflowAction action)
    {
        action.Parameters["source"] = ActionValue;
        action.Parameters["target"] = ActionTarget;
    }

    private void SaveSetValueParameters(WorkflowAction action)
    {
        action.Parameters["target"] = ActionTarget;
        action.Parameters["value"] = ActionValue;
    }

    private void SaveShowMessageParameters(WorkflowAction action)
    {
        action.Parameters["value"] = ActionMessage;
    }

    private void SaveGenericParameters(WorkflowAction action)
    {
        if (string.IsNullOrWhiteSpace(ActionParametersJson)) return;

        try
        {
            var parsedParams = JsonSerializer.Deserialize<Dictionary<string, object>>(ActionParametersJson);
            if (parsedParams != null)
            {
                action.Parameters = parsedParams;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing JSON parameters: {ex.Message}");
        }
    }

    private void SetOptionalParameter(WorkflowAction action, string key, string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            action.Parameters[key] = value;
        }
    }

    private void AddUrlParameter()
    {
        UrlParameters.Add(new UrlParameter());
        StateHasChanged();
    }

    private void RemoveUrlParameter(UrlParameter parameter)
    {
        UrlParameters.Remove(parameter);
        StateHasChanged();
    }

    private void DeleteAction(WorkflowAction action)
    {
        if (SelectedTrigger == null) return;

        SelectedTrigger.Actions.Remove(action);
        
        if (WorkflowDefinition.Events.TryGetValue(SelectedTrigger.Type, out var eventActions))
        {
            var actionToRemove = eventActions.FirstOrDefault(a => a.Id == action.Id);
            if (actionToRemove != null)
            {
                eventActions.Remove(actionToRemove);
            }
        }

        StateHasChanged();
    }

    private ActionTemplate GetActionTemplate(string actionType)
    {
        return ActionTemplates.FirstOrDefault(a => a.ActionType == actionType) 
            ?? new ActionTemplate { Label = actionType, Icon = "fe-square", Description = "Unknown action" };
    }

    private string GetActionDescription(WorkflowAction action)
    {
        return action.ActionType switch
        {
            "callApi" or "saveworkflowconfig" => GetApiActionDescription(action),
            "getValue" => GetGetValueActionDescription(action),
            "setValue" => GetSetValueActionDescription(action),
            "showMessage" => GetShowMessageActionDescription(action),
            _ => GetActionTemplate(action.ActionType).Description
        };
    }

    private string GetApiActionDescription(WorkflowAction action)
    {
        var method = GetActionParameter(action, "method");
        var url = GetActionParameter(action, "url");
        var mode = GetActionParameter(action, "mode");
        
        if (string.IsNullOrEmpty(url))
            return "Configure API call";
        
        var modePrefix = !string.IsNullOrEmpty(mode) ? $"[{mode}] " : "";
        return $"{modePrefix}{method} {url}";
    }

    private string GetGetValueActionDescription(WorkflowAction action)
    {
        var source = GetActionParameter(action, "source");
        var target = GetActionParameter(action, "target");
        return string.IsNullOrEmpty(source) ? "Configure get value" : $"{target} ? {source}";
    }

    private string GetSetValueActionDescription(WorkflowAction action)
    {
        var target = GetActionParameter(action, "target");
        var value = GetActionParameter(action, "value");
        return string.IsNullOrEmpty(target) ? "Configure field value" : $"{target} = {value}";
    }

    private string GetShowMessageActionDescription(WorkflowAction action)
    {
        var message = GetActionParameter(action, "value");
        return string.IsNullOrEmpty(message) ? "Configure message" : message;
    }

    private string GetActionParameter(WorkflowAction action, string key, string defaultValue = "")
    {
        return action.Parameters.TryGetValue(key, out var value) 
            ? value?.ToString() ?? defaultValue 
            : defaultValue;
    }

    #endregion

    #region Route Rules

    private void AddRouteRule()
    {
        NewRouteRuleWhen = "";
        NewRouteRuleStage = "";
        ShowRouteRuleDialog = true;
    }

    private void CloseRouteRuleDialog()
    {
        ShowRouteRuleDialog = false;
    }

    private void SaveRouteRule()
    {
        if (string.IsNullOrWhiteSpace(NewRouteRuleWhen) || string.IsNullOrWhiteSpace(NewRouteRuleStage))
            return;

        WorkflowDefinition.RouteRules.Add(new RouteRule
        {
            Id = Guid.NewGuid().ToString(),
            When = NewRouteRuleWhen,
            GoToStage = NewRouteRuleStage
        });
        
        CloseRouteRuleDialog();
        StateHasChanged();
    }

    private void DeleteRouteRule(RouteRule rule)
    {
        WorkflowDefinition.RouteRules.Remove(rule);
        StateHasChanged();
    }

    #endregion

    #region Assignment Rules

    private void AddAssignmentRule()
    {
        NewAssignmentRuleWhen = "";
        NewAssignmentRuleAssignTo = "";
        ShowAssignmentRuleDialog = true;
    }

    private void CloseAssignmentRuleDialog()
    {
        ShowAssignmentRuleDialog = false;
    }

    private void SaveAssignmentRule()
    {
        if (string.IsNullOrWhiteSpace(NewAssignmentRuleWhen) || string.IsNullOrWhiteSpace(NewAssignmentRuleAssignTo))
            return;

        WorkflowDefinition.AssignmentRules.Add(new AssignmentRule
        {
            Id = Guid.NewGuid().ToString(),
            When = NewAssignmentRuleWhen,
            AssignTo = NewAssignmentRuleAssignTo
        });
        
        CloseAssignmentRuleDialog();
        StateHasChanged();
    }

    private void DeleteAssignmentRule(AssignmentRule rule)
    {
        WorkflowDefinition.AssignmentRules.Remove(rule);
        StateHasChanged();
    }

    #endregion

    #region UI Panel Actions

    private void ToggleProductPanel()
    {
        IsProductPanelCollapsed = !IsProductPanelCollapsed;
        StateHasChanged();
    }

    private async Task HandleProductPanelPinChanged(bool pinned)
    {
        IsProductPanelPinned = pinned;
        IsProductPanelCollapsed = !pinned;
        StateHasChanged();
    }

    private Task HandleProductContextMenu((HierarchyProduct product, MouseEventArgs args) data)
    {
        return Task.CompletedTask;
    }

    private void CloseAllDropdowns()
    {
        if (ActiveMenuNodeId != null)
        {
            ActiveMenuNodeId = null;
            StateHasChanged();
        }
    }

    private void ToggleJsonPanel()
    {
        IsJsonPanelCollapsed = !IsJsonPanelCollapsed;
        StateHasChanged();
    }
    
    private void HandleJsonTabChanged(string tab)
    {
        ActiveJsonTab = tab;
        
        if (tab is TabAddEvent or TabAddAction)
        {
            IsJsonPanelCollapsed = false;
        }
        
        StateHasChanged();
    }
    
    private async Task HandleJsonPanelPinChanged(bool pinned)
    {
        IsJsonPanelCollapsed = true;
        StateHasChanged();
    }
    
    private Task HandleJsonPanelCollapseChanged(bool collapsed)
    {
        IsJsonPanelCollapsed = collapsed;
        StateHasChanged();
        return Task.CompletedTask;
    }

    private void HandleActionTabChanged(string tab)
    {
        ActiveActionTab = tab;
        StateHasChanged();
    }
    
    private Task HandleActionPanelCollapseChanged(bool collapsed)
    {
        ShowActionPanel = !collapsed;
        StateHasChanged();
        return Task.CompletedTask;
    }
    
    private async Task HandleActionPanelPinChanged(bool pinned)
    {
        ShowActionPanel = false;
        StateHasChanged();
    }
    
    private void SelectTriggerAndAddAction(WorkflowTrigger trigger)
    {
        SelectTrigger(trigger);
        ActiveActionTab = TabAddAction;
        ShowActionPanel = true;
        StateHasChanged();
    }

    #endregion

    #region Workflow Actions

    private async void SaveWorkflow()
    {
        if (SelectedProduct == null) return;

        WorkflowJsonHelper.UpdateWorkflowFromTriggers(WorkflowDefinition, Triggers);
        var json = WorkflowJsonHelper.SerializeWorkflow(WorkflowDefinition);
        SelectedProduct.WorkflowConfigJson = json;

        try
        {
            if (!int.TryParse(SelectedProduct.Id, out var productIdInt))
            {
                Console.WriteLine("Invalid product ID");
                return;
            }

            var response = await LicenseService.UpdateProductWorkflow(productIdInt, json);
            
            if (response.IsSuccessful)
            {
                Console.WriteLine("Workflow saved successfully");
            }
            else
            {
                Console.WriteLine($"Error saving workflow: {response.ToError()}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving workflow to API: {ex.Message}");
        }
        
        StateHasChanged();
    }

    private void ExportWorkflow()
    {
        var json = GetWorkflowJson();
        Console.WriteLine("Workflow exported:");
        Console.WriteLine(json);
    }

    private void PublishWorkflow()
    {
        Console.WriteLine("Workflow published");
    }

    private void ValidateWorkflow()
    {
        Console.WriteLine("Workflow validated");
    }
    
    private string GetWorkflowJson()
    {
        try
        {
            return JsonSerializer.Serialize(WorkflowDefinition, new JsonSerializerOptions { WriteIndented = true });
        }
        catch
        {
            return "{ }";
        }
    }

    private async Task CopyWorkflowJson()
    {
        try
        {
            var json = GetWorkflowJson();
            await JSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", json);
            Console.WriteLine("Workflow JSON copied to clipboard");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error copying to clipboard: {ex.Message}");
        }
    }

    private async Task DownloadWorkflowJson()
    {
        try
        {
            var json = GetWorkflowJson();
            var fileName = $"workflow_{SelectedProduct?.Name ?? "untitled"}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);
            var base64 = Convert.ToBase64String(bytes);
            
            await JSRuntime.InvokeVoidAsync("downloadFile", fileName, base64, "application/json");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error downloading JSON: {ex.Message}");
        }
    }

    #endregion

    #region Navigation and Breadcrumb

    private string GetBuilderTitle()
    {
        return SelectedProduct != null 
            ? $"{SelectedProduct.Name} Workflow Builder" 
            : "Workflow Builder";
    }

    private void NavigateTo(string page)
    {
        var targetPath = page == "create" ? "/builder" : $"/builder/{page}";
        NavigationManager.NavigateTo(targetPath);
    }

    private void UpdateBreadcrumb()
    {
        if (SelectedProduct != null)
        {
            LayoutManager.SetBreadcrumb("Studio Builder - Workflow",
                Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck<RenderFragment>(
                    __builder =>
                    {
                        __builder.OpenElement(0, "div");
                        __builder.OpenElement(1, "button");
                        __builder.AddAttribute(2, "class", "breadcrumb-action-btn");
                        __builder.AddAttribute(3, "onclick", EventCallback.Factory.Create(this, SaveWorkflow));
                        __builder.AddContent(4, "Save Draft");
                        __builder.CloseElement();
                        
                        __builder.OpenElement(5, "button");
                        __builder.AddAttribute(6, "class", "breadcrumb-action-btn");
                        __builder.AddAttribute(7, "onclick", EventCallback.Factory.Create(this, ExportWorkflow));
                        __builder.OpenElement(8, "i");
                        __builder.AddAttribute(9, "class", "fe fe-download");
                        __builder.CloseElement();
                        __builder.AddContent(10, " Export");
                        __builder.CloseElement();
                        
                        __builder.OpenElement(11, "button");
                        __builder.AddAttribute(12, "class", "breadcrumb-action-btn primary");
                        __builder.AddAttribute(13, "onclick", EventCallback.Factory.Create(this, PublishWorkflow));
                        __builder.AddContent(14, "Publish");
                        __builder.CloseElement();
                        
                        __builder.CloseElement();
                    }));
        }
        else
        {
            LayoutManager.SetBreadcrumb("Studio Builder - Workflow", null);
        }
    }

    #endregion
}
