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
using System.Collections.Generic;
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Entitlement;
using System.Text.Json;
using Newtonsoft.Json.Linq;

namespace DoWhatta.Web.Products.StudioMobile.Pages.Features.Studio  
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
            await PageWorkflowService.RunSaveWorkflow(section);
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
