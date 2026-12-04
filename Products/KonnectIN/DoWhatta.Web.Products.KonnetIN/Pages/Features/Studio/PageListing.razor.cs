using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Page;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Mapper;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Foundation.Data;
using Higgs.Blazor.Foundation.Extension;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Extenstions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Collections.Generic;
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Entitlement;
using System.Text.Json;
using Newtonsoft.Json.Linq;

namespace DoWhatta.Web.Products.KonnetIN.Pages.Features.Studio  
{
    public partial class PageListing : PageBase<PageSectionsResponceDTO, HiggsField, FeaturePageResponse>
    {
        private bool _childDataLoaded = false;
        private bool ShowExtendedContent = false;
        private HiggsField SelectedField { get; set; } = new();
        protected override FeaturePageResponse GetSelectedEntity()
        {
            var entity = base.PageNavigator.GetPayload<FeaturePageResponse>("selected-page", removeAfterRead: true);
            return entity;
            
        }
           

        protected override async Task<List<PageSectionsResponceDTO>> GetParentListAsync(FeaturePageResponse selected)
        { 

           return await LicenseService.GetAllSectionWithHiggsField(selected.Id); 
        }

        protected override HiggsControlType GetPageControlType() => HiggsControlType.HiggsListBoxWithTabAction;

        protected override async Task<List<HiggsField>> GetChildListAsync(int parentId)
        {
           List<HiggsField> FieldsList = (await LicenseService.GetAllHiggsFieldbySection(parentId))?.ToList() ?? new List<HiggsField>();
           return FieldsList;
        }

        protected override HiggsFormType GetFormType() => HiggsFormType.ListView;
        protected override string GetPageTypeName() => "Page";
        protected override string GetParentDisplayField() => "PageTitle";
        protected override string GetChildDisplayField() => "Placeholder";
        protected override string GetTitlePropertyName() => "Name";
        protected override string GetDescriptionTemplate() => "Design your own handcrafted page for {EntityName}";
        protected override string GetPageTitle() => SelectedEntity.PageTitle;
        protected override string GetBannerImage() => iThemeService.backgroundImage("images/pictures/16w.jpg");

        public override Task OnPageClicked((object? item, HiggsActionType action) args)
        {
            var (item, action) = args;
            if (item is FeaturePageResponse page)
            {
                switch (action)
                {
                    case HiggsActionType.View:
                        base.PageNavigator.NavigateWithPayload("/pagedetails", page, "selected-pagedetail");
                        break;
                    case HiggsActionType.Create:
                        Console.WriteLine("Create new page action");
                        break;
                    case HiggsActionType.Edit:
                        Console.WriteLine($"Editing page {page.PageTitle}");
                        break;
                    case HiggsActionType.Delete:            
                        Console.WriteLine($"Deleting page {page.PageTitle}");
                        break;
                }
            }

            return Task.CompletedTask;
        }

        private Task OnParentActionHandler(FeaturePageResponse? Selected)
        {
            // Handle child item click
            return Task.CompletedTask;
        }

        public Task OnChildActionHandler((object? item, HiggsActionType action) args)
        {
            var (item, action) = args;
            if (item is PageFieldResponse page)
            {
                switch (action)
                {
                    case HiggsActionType.View:
                        base.PageNavigator.NavigateWithPayload("/pagedetails", page, "selected-pagedetail");
                        break;
                    case HiggsActionType.Create:
                        Console.WriteLine("Create new page action");
                        break;
                    case HiggsActionType.Edit:
                        SelectedField = page.ToHiggsField();
                        ShowExtendedContent = true;
                        this.StateHasChanged();
                        Console.WriteLine($"Editing page {page.FieldName}");
                        break;
                    case HiggsActionType.Delete:
                        Console.WriteLine($"Deleting page {page.FieldName}");
                        break;
                }
            }

            return Task.CompletedTask;
        }


        public async Task OnParentActionAccordion(string parentId, HiggsActionType expand)
        {
            if (int.TryParse(parentId, out var id))
            {
                ChildList = await GetChildListAsync(id);
                PageBuilder.Child.Data = ChildList;
                StateHasChanged();
            }
        }



        private async Task HandleFormSave(PageSectionsResponceDTO section)
        {
            try
            {
                // Run the OnSave workflow which will trigger both Save and SaveWorkflowConfig handlers
                await PageWorkflowService.RunSaveWorkflow(section);
                Console.WriteLine("Form saved successfully via workflow");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving form: {ex.Message}");
                // Handle error - show message to user
            }
        }

        /// <summary>
        /// Handles section load event by running the OnLoad workflow.
        /// This can be used to initialize default values, load related data, etc.
        /// </summary>
        private async Task HandleSectionLoad(PageSectionsResponceDTO section)
        {
            try
            {
                await PageWorkflowService.RunLoadWorkflow(section, SelectedEntity);
                Console.WriteLine("Section loaded and initialized via workflow");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading section: {ex.Message}");
            }
        }

        /// <summary>
        /// Handles field validation by running a custom OnValidate workflow event.
        /// </summary>
        private async Task HandleValidation(PageSectionsResponceDTO section)
        {
            try
            {
                await PageWorkflowService.RunCustomWorkflow(section, "OnValidate", SelectedEntity);
                Console.WriteLine("Validation completed via workflow");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Validation error: {ex.Message}");
            }
        }

        /// <summary>
        /// Saves workflow configuration for a section programmatically.
        /// This can be called from a workflow builder UI.
        /// </summary>
        private async Task SaveSectionWorkflow(PageSectionsResponceDTO section, string workflowJson)
        {
            try
            {
                await PageWorkflowService.SaveSectionWorkflowConfig(section, workflowJson);
                Console.WriteLine("Section workflow configuration saved");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving workflow config: {ex.Message}");
            }
        }

        private void OpenPropertyMenu(HiggsField field)
        {
            SelectedField = field;
            ShowExtendedContent = true;
        }

        private void ClosePropertyMenu()
        {
            ShowExtendedContent = false;
        }

        private async Task OnPropertySave(HiggsField field)
        {
            // handle save
            Console.WriteLine("Saved: " + field.DisplayName);
        }

        private async Task OnFieldChanged(HiggsField field)
        {
            // live update
            Console.WriteLine("Changed: " + field.DisplayName);
        }

    }
}