using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Page;
using DoWhatta.Web.Platform.Service.Entitlement;
using Higgs.Blazor;
using Higgs.Blazor.Foundation.Extension;
using System.Collections.Generic;
using System.Threading.Tasks;
using static C365Connector.Web.Service.AdminService.Client.DoWhattaEndpoints.Platform;

namespace DoWhatta.Web.Products.StudioMobile.Pages.Features.Studio
{
    public partial class ProductFeature : PageBase<ProductFeatureResponse, FeaturePageResponse, ProductResponse>
    {
        protected override void OnInitialized()
        {
           // AppStateService.SetTitle(SelectedEntity.Name);
            base.OnInitialized();
        }

        protected override ProductResponse GetSelectedEntity()
        { 
            var entity = base.PageNavigator.GetPayload<ProductResponse>("selected-product", removeAfterRead: true);
            if (entity != null)
            {
               // AppStateService.SetCustomTitle(entity.Name);
            }
            return entity;
        }

        protected override async Task<List<ProductFeatureResponse>> GetParentListAsync(ProductResponse selected)
            => await LicenseService.GetAllFeaturebyProduct(selected.Id);

        protected override async Task<List<FeaturePageResponse>> GetChildListAsync(int parentId)
            => (await LicenseService.GetAllPagebyFeature(parentId))?.ToList() ?? new List<FeaturePageResponse>();

        protected override HiggsFormType GetFormType() => HiggsFormType.ListView;
        protected override string GetPageTypeName() => "Features";
        protected override string GetParentDisplayField() => "FeatureName";
        protected override string GetChildDisplayField() => "PageTitle";
        protected override string GetTitlePropertyName() => "Name";
        protected override string GetDescriptionTemplate() => "Design your own handcrafted feature for {EntityName}"; 
        protected override HiggsControlType GetPageControlType() => HiggsControlType.HiggsAccordionWithAction;
        protected override string GetBannerImage() => iThemeService.backgroundImage("images/pictures/24w.jpg");
        protected override string GetPageTitle() => SelectedEntity.Name;
        public override async Task OnPageClicked((object? item, HiggsActionType action) args)
        {
            var (item, action) = args;
            if (item is FeaturePageResponse page)
            {
                switch (action)
                {
                    case HiggsActionType.View:
                    case HiggsActionType.Edit:                    
                        base.PageNavigator.NavigateWithPayload("/page", page, "selected-page");
                        break;
                    case HiggsActionType.Create:
                        Console.WriteLine("Create new page action");
                        break;
                    case HiggsActionType.Delete:
                        Console.WriteLine($"Deleting page {page.PageTitle}");
                        break;
                }
            }
        }
        private Task OnParentActionHandler(ProductResponse? Selected)
        {
            // Handle child item click
            base.PageNavigator.NavigateWithPayload("/pagedetails", Selected, "create-feature");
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


    }
}
