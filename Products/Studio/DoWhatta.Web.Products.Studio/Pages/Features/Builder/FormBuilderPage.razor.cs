using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Web.Products.Studio.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;

namespace DoWhatta.Web.Products.Studio.Pages.Features.Builder;

public partial class FormBuilderPage : ComponentBase, IDisposable
{
    [Parameter]
    public string? PageId { get; set; }

    private bool IsInitialPageLoading = true;
    private bool ShowBuilder = false;
    
    // Product Selection
    private List<HierarchyProduct> Products = new();
    private string? SelectedProductId;
    private HierarchyProduct? SelectedProduct => Products.FirstOrDefault(p => p.Id == SelectedProductId);
    private bool IsProductPanelCollapsed = false;
    private bool IsProductPanelPinned = true;
    private string? ActiveMenuNodeId;
    
    // Page Selection
    private HierarchyFeature? SelectedFeature;
    private HierarchyPage? SelectedPage;
    
    // Active Tab
    private FormBuilderTab ActiveTab = FormBuilderTab.Structure;
    
    // Page Data
    private FormPageDefinition? CurrentPage;
    private List<FormFieldTemplate> FieldTemplates = new();
    
    // UI State
    private FormSectionDefinition? SelectedSection;
    private FormFieldDefinition? SelectedField;
    private FormBuilderInspectorContext InspectorContext = FormBuilderInspectorContext.None;
    
    // Inspector Panel State
    private bool IsInspectorPanelCollapsed = true;
    private List<string> InspectorTabs = new() { "Properties", "Validation", "Binding", "Visibility" };
    private string ActiveInspectorTab = "Properties";
    
    // Field Palette State
    private bool IsFieldPaletteCollapsed = false;
    private string FieldPaletteSearchQuery = "";
    
    // Drag and Drop
    private FormFieldTemplate? DraggingFieldTemplate;
    private FormFieldDefinition? DraggingField;
    private int? DropTargetSectionIndex;
    private int? DropTargetFieldIndex;
    
    // Dialogs
    private bool ShowAddSectionDialogState = false;
    private string NewSectionName = "";
    private string NewSectionIcon = "fe-layers";
    private string NewSectionLayoutStyle = "Single";
    private string NewSectionDescription = "";
    
    // Add Section Panel State
    private string AddSectionTab { get; set; } = "template"; // "template" or "custom"
    private string? SelectedSectionTemplateId { get; set; }
    
    // Section Templates
    private List<SectionTemplate> SectionTemplates { get; set; } = new()
    {
        new SectionTemplate
        {
            Id = "personal-info",
            Name = "Personal Information",
            Description = "Name, email, phone, and contact details",
            Icon = "fe-user",
            FieldCount = 5,
            IsPopular = true
        },
        new SectionTemplate
        {
            Id = "address",
            Name = "Address Details",
            Description = "Street, city, state, postal code, country",
            Icon = "fe-map-pin",
            FieldCount = 5,
            IsPopular = true
        },
        new SectionTemplate
        {
            Id = "employment",
            Name = "Employment Information",
            Description = "Job title, company, department, start date",
            Icon = "fe-briefcase",
            FieldCount = 4,
            IsPopular = false
        },
        new SectionTemplate
        {
            Id = "custom",
            Name = "Blank Section",
            Description = "Start with an empty section",
            Icon = "fe-plus-square",
            FieldCount = 0,
            IsPopular = false
        }
    };

    protected override void OnInitialized()
    {
        ShowBuilder = true;
        NavigationManager.LocationChanged += OnLocationChanged;
        InitializeFieldTemplates();
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        StateHasChanged();
        UpdateBreadcrumb();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await Task.Delay(100);

            try
            {
                await LoadProductsFromAPI();
                await Task.Delay(300);

                if (!string.IsNullOrEmpty(PageId))
                {
                    await LoadPageFromHierarchy(PageId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in OnAfterRenderAsync: {ex.Message}");
            }
            finally
            {
                UpdateBreadcrumb();
                IsInitialPageLoading = false;
                StateHasChanged();
            }
        }
    }

    private async Task LoadProductsFromAPI()
    {
        try
        {
            await Task.Delay(100);

            var apiProducts = await LicenseService.GetAllProductbyOrganization(1);

            await Task.Delay(100);

            if (apiProducts != null && apiProducts.Any())
            {
                var productsList = new List<HierarchyProduct>();

                foreach (var product in apiProducts)
                {
                    try
                    {
                        var hierarchyProduct = new HierarchyProduct
                        {
                            Id = product.Id.ToString(),
                            Name = product.Name,
                            Code = product.Code ?? string.Empty,
                            ProductType = 0,
                            Features = new List<HierarchyFeature>()
                        };

                        productsList.Add(hierarchyProduct);

                        await Task.Delay(50);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error loading product {product.Id}: {ex.Message}");
                    }
                }

                Products = productsList;
            }
            else
            {
                Products = new List<HierarchyProduct>();
            }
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
        SelectedFeature = null;
        SelectedPage = null;
        ActiveMenuNodeId = null;

        UpdateBreadcrumb();

        if (product.Features == null || !product.Features.Any())
        {
            await LoadProductFeatures(product);
        }

        StateHasChanged();
    }

    private async Task LoadProductFeatures(HierarchyProduct product)
    {
        try
        {
            var apiFeatures = await LicenseService.GetAllFeaturebyProduct(int.Parse(product.Id));

            if (apiFeatures != null && apiFeatures.Any())
            {
                var featuresList = new List<HierarchyFeature>();
                
                foreach (var feature in apiFeatures)
                {
                    var hierarchyFeature = await MapFeatureToHierarchy(feature);
                    featuresList.Add(hierarchyFeature);
                }
                
                product.Features = featuresList;
            }
            else
            {
                product.Features = new List<HierarchyFeature>();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading features for product {product.Id}: {ex.Message}");
            product.Features = new List<HierarchyFeature>();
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
            Id = fieldResponse.PageFieldId.ToString(),
            PageSectionId = fieldResponse.PageSectionId.ToString(),
            FieldName = fieldResponse.FieldName ?? string.Empty,
            FieldType = fieldResponse.FieldType.ToString(),
            DisplayOrder = fieldResponse.DisplayOrder ?? 0
        };
    }

    private async Task LoadPageFromHierarchy(string pageId)
    {
        // Search through loaded products to find the page
        foreach (var product in Products)
        {
            if (product.Features == null || !product.Features.Any())
            {
                await LoadProductFeatures(product);
            }

            foreach (var feature in product.Features ?? Enumerable.Empty<HierarchyFeature>())
            {
                var page = feature.Pages?.FirstOrDefault(p => p.Id == pageId);
                if (page != null)
                {
                    SelectedProductId = product.Id;
                    SelectedFeature = feature;
                    SelectedPage = page;
                    await LoadPageData(page);
                    return;
                }
            }
        }

        // If not found, create a default page
        await LoadPageData(null);
    }

    private void SelectPageFromHierarchy(HierarchyPage page)
    {
        SelectedPage = page;
        LoadPageData(page).Wait();
        StateHasChanged();
    }

    private void InitializeFieldTemplates()
    {
        FieldTemplates = new List<FormFieldTemplate>
        {
            // Basic Fields
            new() { Type = "Text", Label = "Text", Description = "Single-line text input", Icon = "fe-type", Category = "Basic" },
            new() { Type = "Number", Label = "Number", Description = "Numeric input", Icon = "fe-hash", Category = "Basic" },
            new() { Type = "Email", Label = "Email", Description = "Email address input", Icon = "fe-at-sign", Category = "Basic" },
            new() { Type = "Phone", Label = "Phone", Description = "Phone number input", Icon = "fe-phone", Category = "Basic" },
            new() { Type = "Textarea", Label = "Textarea", Description = "Multi-line text input", Icon = "fe-align-left", Category = "Basic" },
            new() { Type = "Date", Label = "Date", Description = "Date picker", Icon = "fe-calendar", Category = "Basic" },
            new() { Type = "Time", Label = "Time", Description = "Time picker", Icon = "fe-clock", Category = "Basic" },
            new() { Type = "DateTime", Label = "Date Time", Description = "Date and time picker", Icon = "fe-calendar", Category = "Basic" },
            new() { Type = "Checkbox", Label = "Checkbox", Description = "Single checkbox", Icon = "fe-check-square", Category = "Basic" },
            new() { Type = "Radio", Label = "Radio", Description = "Radio button group", Icon = "fe-circle", Category = "Basic" },
            new() { Type = "Select", Label = "Select", Description = "Dropdown selection", Icon = "fe-list", Category = "Basic" },
            new() { Type = "MultiSelect", Label = "Multi Select", Description = "Multiple selection dropdown", Icon = "fe-check-circle", Category = "Basic" },
            
            // Layout Fields
            new() { Type = "SectionHeader", Label = "Section Header", Description = "Section title", Icon = "fe-type", Category = "Layout" },
            new() { Type = "Divider", Label = "Divider", Description = "Horizontal line", Icon = "fe-minus", Category = "Layout" },
            new() { Type = "InfoText", Label = "Info Text", Description = "Informational text", Icon = "fe-info", Category = "Layout" },
            new() { Type = "Spacer", Label = "Spacer", Description = "Vertical space", Icon = "fe-move-vertical", Category = "Layout" },
            
            // System Fields
            new() { Type = "Hidden", Label = "Hidden Field", Description = "Hidden input", Icon = "fe-eye-off", Category = "System" },
            new() { Type = "AutoNumber", Label = "Auto Number", Description = "Auto-generated number", Icon = "fe-hash", Category = "System" },
            new() { Type = "Computed", Label = "Computed Field", Description = "Calculated value", Icon = "fe-cpu", Category = "System" },
            new() { Type = "GeoLocation", Label = "Geo Location", Description = "GPS coordinates", Icon = "fe-map-pin", Category = "System" }
        };
    }

    private async Task LoadPageData(HierarchyPage? hierarchyPage)
    {
        try
        {
            if (hierarchyPage != null && hierarchyPage.Sections != null && hierarchyPage.Sections.Any())
            {
                // Map from HierarchyPage to FormPageDefinition
                CurrentPage = new FormPageDefinition
                {
                    Id = hierarchyPage.Id,
                    FeatureId = hierarchyPage.FeatureId,
                    PageTitle = hierarchyPage.PageTitle,
                    LayoutType = "Single Page",
                    ShowSectionHeaders = true,
                    InitialVisibility = "Visible",
                    Sections = hierarchyPage.Sections.Select(s => new FormSectionDefinition
                    {
                        Id = s.Id,
                        PageId = s.PageId,
                        SectionName = s.PageTitle,
                        Icon = "fe-layers",
                        LayoutStyle = "Single",
                        Enabled = true,
                        DisplayOrder = s.DisplayOrder,
                        Fields = s.Fields?.Select(f => new FormFieldDefinition
                        {
                            Id = f.Id,
                            PageSectionId = f.PageSectionId,
                            FieldName = f.FieldName,
                            Label = f.FieldName,
                            FieldType = f.FieldType,
                            Enabled = true,
                            DisplayOrder = f.DisplayOrder
                        }).ToList() ?? new List<FormFieldDefinition>()
                    }).ToList()
                };
            }
            else
            {
                // Create default page structure
                CurrentPage = new FormPageDefinition
                {
                    Id = PageId ?? Guid.NewGuid().ToString(),
                    PageTitle = hierarchyPage?.PageTitle ?? "New Page",
                    LayoutType = "Single Page",
                    ShowSectionHeaders = true,
                    InitialVisibility = "Visible",
                    Sections = new List<FormSectionDefinition>()
                };
            }

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading page data: {ex.Message}");
            CurrentPage = new FormPageDefinition
            {
                Id = PageId ?? Guid.NewGuid().ToString(),
                PageTitle = "New Page",
                Sections = new List<FormSectionDefinition>()
            };
        }
    }

    #region Product Panel Management

    private void ToggleProductPanel()
    {
        IsProductPanelCollapsed = !IsProductPanelCollapsed;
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

    #endregion

    #region Tab Management

    private void SwitchTab(FormBuilderTab tab)
    {
        ActiveTab = tab;
        
        if (tab == FormBuilderTab.Structure)
        {
            IsFieldPaletteCollapsed = true;
            SelectedField = null;
            if (SelectedSection != null)
            {
                InspectorContext = FormBuilderInspectorContext.Section;
                IsInspectorPanelCollapsed = false;
            }
        }
        else if (tab == FormBuilderTab.Form)
        {
            IsFieldPaletteCollapsed = false;
            InspectorContext = FormBuilderInspectorContext.None;
        }
        
        StateHasChanged();
    }

    #endregion

    #region Section Management

    private void ShowAddSectionDialogMethod()
    {
        NewSectionName = "";
        NewSectionIcon = "fe-layers";
        NewSectionLayoutStyle = "Single";
        NewSectionDescription = "";
        SelectedSectionTemplateId = null;
        AddSectionTab = "template";
        ShowAddSectionDialogState = true;
    }

    private void CloseAddSectionDialog()
    {
        ShowAddSectionDialogState = false;
        SelectedSectionTemplateId = null;
    }
    
    private Task HandleAddSectionTabChanged(string tab)
    {
        AddSectionTab = tab;
        StateHasChanged();
        return Task.CompletedTask;
    }
    
    private void SelectSectionTemplate(string templateId)
    {
        SelectedSectionTemplateId = templateId;
        var template = SectionTemplates.FirstOrDefault(t => t.Id == templateId);
        if (template != null)
        {
            NewSectionName = template.Name;
            NewSectionDescription = template.Description;
            NewSectionIcon = template.Icon;
        }
        StateHasChanged();
    }
    
    private async Task AddSectionFromTemplate()
    {
        if (CurrentPage == null) return;

        var template = SectionTemplates.FirstOrDefault(t => t.Id == SelectedSectionTemplateId);
        if (template == null) return;

        var newSection = new FormSectionDefinition
        {
            Id = Guid.NewGuid().ToString(),
            PageId = CurrentPage.Id,
            SectionName = string.IsNullOrWhiteSpace(NewSectionName) ? template.Name : NewSectionName,
            Description = NewSectionDescription,
            Icon = NewSectionIcon,
            LayoutStyle = NewSectionLayoutStyle,
            Enabled = true,
            DisplayOrder = CurrentPage.Sections.Count,
            Fields = new List<FormFieldDefinition>()
        };

        // Add pre-defined fields based on template
        if (template.Id == "personal-info")
        {
            newSection.Fields = new List<FormFieldDefinition>
            {
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "First Name", Label = "First Name", FieldType = "Text", DisplayOrder = 0, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Last Name", Label = "Last Name", FieldType = "Text", DisplayOrder = 1, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Email", Label = "Email Address", FieldType = "Email", DisplayOrder = 2, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Phone", Label = "Phone Number", FieldType = "Phone", DisplayOrder = 3, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Date of Birth", Label = "Date of Birth", FieldType = "Date", DisplayOrder = 4, Enabled = true }
            };
        }
        else if (template.Id == "address")
        {
            newSection.Fields = new List<FormFieldDefinition>
            {
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Street", Label = "Street Address", FieldType = "Text", DisplayOrder = 0, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "City", Label = "City", FieldType = "Text", DisplayOrder = 1, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "State", Label = "State/Province", FieldType = "Text", DisplayOrder = 2, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Postal Code", Label = "Postal Code", FieldType = "Text", DisplayOrder = 3, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Country", Label = "Country", FieldType = "Select", DisplayOrder = 4, Enabled = true }
            };
        }
        else if (template.Id == "employment")
        {
            newSection.Fields = new List<FormFieldDefinition>
            {
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Job Title", Label = "Job Title", FieldType = "Text", DisplayOrder = 0, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Company", Label = "Company Name", FieldType = "Text", DisplayOrder = 1, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Department", Label = "Department", FieldType = "Text", DisplayOrder = 2, Enabled = true },
                new FormFieldDefinition { Id = Guid.NewGuid().ToString(), FieldName = "Start Date", Label = "Start Date", FieldType = "Date", DisplayOrder = 3, Enabled = true }
            };
        }

        CurrentPage.Sections.Add(newSection);
        CloseAddSectionDialog();
        await InvokeAsync(StateHasChanged);
    }
    
    private async Task AddCustomSection()
    {
        if (CurrentPage == null || string.IsNullOrWhiteSpace(NewSectionName)) return;

        var newSection = new FormSectionDefinition
        {
            Id = Guid.NewGuid().ToString(),
            PageId = CurrentPage.Id,
            SectionName = NewSectionName,
            Description = NewSectionDescription,
            Icon = NewSectionIcon,
            LayoutStyle = NewSectionLayoutStyle,
            Enabled = true,
            DisplayOrder = CurrentPage.Sections.Count,
            Fields = new List<FormFieldDefinition>()
        };

        CurrentPage.Sections.Add(newSection);
        CloseAddSectionDialog();
        await InvokeAsync(StateHasChanged);
    }

    private void SaveNewSection()
    {
        if (string.IsNullOrWhiteSpace(NewSectionName) || CurrentPage == null) return;

        var newSection = new FormSectionDefinition
        {
            Id = Guid.NewGuid().ToString(),
            PageId = CurrentPage.Id,
            SectionName = NewSectionName,
            Icon = NewSectionIcon,
            LayoutStyle = NewSectionLayoutStyle,
            Enabled = true,
            DisplayOrder = CurrentPage.Sections.Count,
            Fields = new List<FormFieldDefinition>()
        };

        CurrentPage.Sections.Add(newSection);
        CloseAddSectionDialog();
        StateHasChanged();
    }

    private void SelectSection(FormSectionDefinition section)
    {
        SelectedSection = section;
        SelectedField = null;
        InspectorContext = FormBuilderInspectorContext.Section;
        IsInspectorPanelCollapsed = false;
        StateHasChanged();
    }

    private void ToggleSectionEnabled(FormSectionDefinition section)
    {
        section.Enabled = !section.Enabled;
        StateHasChanged();
    }

    private void DeleteSection(FormSectionDefinition section)
    {
        if (CurrentPage == null) return;
        
        CurrentPage.Sections.Remove(section);
        
        if (SelectedSection == section)
        {
            SelectedSection = null;
            InspectorContext = FormBuilderInspectorContext.None;
        }
        
        StateHasChanged();
    }

    private void MoveSectionUp(FormSectionDefinition section)
    {
        if (CurrentPage == null) return;
        
        var index = CurrentPage.Sections.IndexOf(section);
        if (index > 0)
        {
            CurrentPage.Sections.RemoveAt(index);
            CurrentPage.Sections.Insert(index - 1, section);
            ReorderSections();
            StateHasChanged();
        }
    }

    private void MoveSectionDown(FormSectionDefinition section)
    {
        if (CurrentPage == null) return;
        
        var index = CurrentPage.Sections.IndexOf(section);
        if (index < CurrentPage.Sections.Count - 1)
        {
            CurrentPage.Sections.RemoveAt(index);
            CurrentPage.Sections.Insert(index + 1, section);
            ReorderSections();
            StateHasChanged();
        }
    }

    private void ReorderSections()
    {
        if (CurrentPage == null) return;
        
        for (int i = 0; i < CurrentPage.Sections.Count; i++)
        {
            CurrentPage.Sections[i].DisplayOrder = i;
        }
    }

    #endregion

    #region Field Management

    private void SelectField(FormFieldDefinition field)
    {
        SelectedField = field;
        SelectedSection = CurrentPage?.Sections.FirstOrDefault(s => s.Id == field.PageSectionId);
        InspectorContext = FormBuilderInspectorContext.Field;
        IsInspectorPanelCollapsed = false;
        ActiveInspectorTab = "Properties";
        StateHasChanged();
    }

    private void AddFieldToSection(FormSectionDefinition section, FormFieldTemplate template)
    {
        var newField = new FormFieldDefinition
        {
            Id = Guid.NewGuid().ToString(),
            PageSectionId = section.Id,
            FieldName = $"New {template.Label}",
            Label = $"New {template.Label}",
            FieldType = template.Type,
            Enabled = true,
            DisplayOrder = section.Fields.Count
        };

        section.Fields.Add(newField);
        SelectField(newField);
        StateHasChanged();
    }

    private void ToggleFieldEnabled(FormFieldDefinition field)
    {
        field.Enabled = !field.Enabled;
        StateHasChanged();
    }

    private void DeleteField(FormFieldDefinition field)
    {
        var section = CurrentPage?.Sections.FirstOrDefault(s => s.Id == field.PageSectionId);
        if (section != null)
        {
            section.Fields.Remove(field);
            
            if (SelectedField == field)
            {
                SelectedField = null;
                InspectorContext = FormBuilderInspectorContext.None;
            }
            
            StateHasChanged();
        }
    }

    private void MoveFieldUp(FormFieldDefinition field)
    {
        var section = CurrentPage?.Sections.FirstOrDefault(s => s.Id == field.PageSectionId);
        if (section == null) return;
        
        var index = section.Fields.IndexOf(field);
        if (index > 0)
        {
            section.Fields.RemoveAt(index);
            section.Fields.Insert(index - 1, field);
            ReorderFields(section);
            StateHasChanged();
        }
    }

    private void MoveFieldDown(FormFieldDefinition field)
    {
        var section = CurrentPage?.Sections.FirstOrDefault(s => s.Id == field.PageSectionId);
        if (section == null) return;
        
        var index = section.Fields.IndexOf(field);
        if (index < section.Fields.Count - 1)
        {
            section.Fields.RemoveAt(index);
            section.Fields.Insert(index + 1, field);
            ReorderFields(section);
            StateHasChanged();
        }
    }

    private void ReorderFields(FormSectionDefinition section)
    {
        for (int i = 0; i < section.Fields.Count; i++)
        {
            section.Fields[i].DisplayOrder = i;
        }
    }

    #endregion

    #region Field Palette

    private IEnumerable<IGrouping<string, FormFieldTemplate>> GetGroupedFieldTemplates()
    {
        var filtered = FieldTemplates.AsEnumerable();
        
        if (!string.IsNullOrWhiteSpace(FieldPaletteSearchQuery))
        {
            filtered = filtered.Where(t =>
                t.Label.Contains(FieldPaletteSearchQuery, StringComparison.OrdinalIgnoreCase) ||
                t.Description.Contains(FieldPaletteSearchQuery, StringComparison.OrdinalIgnoreCase));
        }
        
        return filtered.GroupBy(t => t.Category);
    }

    private string GetFieldIcon(string fieldType)
    {
        var template = FieldTemplates.FirstOrDefault(t => t.Type == fieldType);
        return template?.Icon ?? "fe-square";
    }

    #endregion

    #region Inspector Panel

    private void HandleInspectorTabChanged(string tab)
    {
        ActiveInspectorTab = tab;
        StateHasChanged();
    }

    private void HandleInspectorPinChanged(bool pinned)
    {
        IsInspectorPanelCollapsed = true;
        StateHasChanged();
    }

    private void HandleInspectorCollapseChanged(bool collapsed)
    {
        IsInspectorPanelCollapsed = collapsed;
        StateHasChanged();
    }

    private void ToggleInspectorPanel()
    {
        IsInspectorPanelCollapsed = !IsInspectorPanelCollapsed;
        StateHasChanged();
    }

    #endregion

    #region Navigation and Actions

    private void NavigateBack()
    {
        NavigationManager.NavigateTo("/builder");
    }

    private async Task SaveDraft()
    {
        Console.WriteLine("Form saved as draft");
        await Task.CompletedTask;
    }

    private async Task RuntimePreview()
    {
        Console.WriteLine("Launching runtime preview");
        await Task.CompletedTask;
    }

    private async Task Publish()
    {
        Console.WriteLine("Publishing form");
        await Task.CompletedTask;
    }

    private void NavigateTo(string page)
    {
        var targetPath = page == "create" ? "/builder" : $"/builder/{page}";
        NavigationManager.NavigateTo(targetPath);
    }

    #endregion

    #region Helper Methods

    private string GetPageTitle()
    {
        if (SelectedProduct != null && SelectedPage != null)
        {
            return $"{SelectedProduct.Name} : {SelectedPage.PageTitle}";
        }
        return CurrentPage?.PageTitle ?? "Form Builder";
    }

    private string GetBuilderTitle()
    {
        if (SelectedProduct != null && SelectedPage != null)
        {
            return $"{SelectedProduct.Name} Form Builder : {SelectedPage.PageTitle}";
        }
        return "Form Builder";
    }

    private string GetBindingIcon(FormFieldDefinition field)
    {
        if (!string.IsNullOrEmpty(field.BindToEntity) && !string.IsNullOrEmpty(field.BindToProperty))
        {
            return "fe-link";
        }
        return "fe-circle";
    }

    private string GetFieldTypeLabel(string fieldType)
    {
        var template = FieldTemplates.FirstOrDefault(t => t.Type == fieldType);
        return template?.Label ?? fieldType;
    }

    #endregion

    public void Dispose()
    {
        LayoutManager.ClearBreadcrumb();
        NavigationManager.LocationChanged -= OnLocationChanged;
    }

    private void UpdateBreadcrumb()
    {
        var pageTitle = GetPageTitle();
        
        LayoutManager.SetBreadcrumb($"Form Builder : {pageTitle}",
            Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck<RenderFragment>(
                __builder =>
                {
                    __builder.OpenElement(0, "div");
                    __builder.OpenElement(1, "button");
                    __builder.AddAttribute(2, "class", "breadcrumb-action-btn");
                    __builder.AddAttribute(3, "onclick", EventCallback.Factory.Create(this, SaveDraft));
                    __builder.AddContent(4, "Save Draft");
                    __builder.CloseElement();
                    
                    __builder.OpenElement(5, "button");
                    __builder.AddAttribute(6, "class", "breadcrumb-action-btn");
                    __builder.AddAttribute(7, "onclick", EventCallback.Factory.Create(this, RuntimePreview));
                    __builder.OpenElement(8, "i");
                    __builder.AddAttribute(9, "class", "fe fe-eye");
                    __builder.CloseElement();
                    __builder.AddContent(10, " Preview");
                    __builder.CloseElement();
                    
                    __builder.OpenElement(11, "button");
                    __builder.AddAttribute(12, "class", "breadcrumb-action-btn primary");
                    __builder.AddAttribute(13, "onclick", EventCallback.Factory.Create(this, Publish));
                    __builder.AddContent(14, "Publish");
                    __builder.CloseElement();
                    
                    __builder.CloseElement();
                }));
    }
}
