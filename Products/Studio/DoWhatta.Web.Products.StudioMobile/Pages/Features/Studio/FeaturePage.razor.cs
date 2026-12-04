using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using Higgs.Blazor;
using Microsoft.AspNetCore.Components;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Higgs.Blazor.Foundation.Extension;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Page;

namespace DoWhatta.Web.Products.StudioMobile.Pages.Features.Studio
{
    public partial class FeaturePage : PageBase<object, object, object>
    {
        [Parameter] public string type { get; set; }

        public HiggsActionType ActionType { get; set; } = HiggsActionType.View;

        protected override object GetSelectedEntity()
        {
            switch (type?.ToLowerInvariant())
            {
                case "feature":
                    return base.PageNavigator.GetPayload<ProductResponse>("selected-product", removeAfterRead: true);
                case "page":
                    return base.PageNavigator.GetPayload<ProductResponse>("selected-feature", removeAfterRead: true);
                case "sections":
                    return base.PageNavigator.GetPayload<FeaturePageResponse>("selected-page", removeAfterRead: true);
                case "fields":
                    return base.PageNavigator.GetPayload<PageSectionResponse>("selected-section", removeAfterRead: true);
                default:
                    return null;
            }
        }

        protected override HiggsFormType GetFormType() => HiggsFormType.ListView;

        protected override HiggsControlType GetPageControlType() => HiggsControlType.HiggsFormView;

        protected override async Task<List<object>> GetParentListAsync(object selected)
        {
            switch (type?.ToLowerInvariant())
            {
                case "feature":
                    if (selected is ProductResponse product)
                        return (await LicenseService.GetAllFeaturebyProduct(product.Id)).Cast<object>().ToList();
                    break;
                case "page":
                    if (selected is FeaturePageResponse feature)
                        return (await LicenseService.GetAllPagebyFeature(feature.Id)).Cast<object>().ToList();
                    break;
                case "sections":
                    if (selected is FeaturePageResponse page)
                        return (await LicenseService.GetAllSectionbyPage(page.Id)).Cast<object>().ToList();
                    break;
                case "fields":
                    if (selected is PageSectionResponse section)
                        return (await LicenseService.GetAllSectionbyPage(section.Id)).Cast<object>().ToList();
                    break;
               
            }
            return new List<object>();
        }

        protected override async Task<List<object>> GetChildListAsync(int parentId)
        {
            switch (type?.ToLowerInvariant())
            {
                case "feature":
                    return (await LicenseService.GetAllPagebyFeature(parentId)).Cast<object>().ToList();
                case "section":
                    return (await LicenseService.GetAllFieldbySection(parentId)).Cast<object>().ToList();
                
            }
            return new List<object>();
        }

        protected override string GetPageTypeName() => type == "feature" ? "feature" : "page";
        protected override string GetParentDisplayField() => type == "feature" ? "FeatureName" : "PageTitle";
        protected override string GetChildDisplayField() => type == "feature" ? "PageTitle" : "FieldName";
        protected override string GetTitlePropertyName() => "Name";
        protected override string GetDescriptionTemplate() => type == "feature"
            ? "Design your own handcrafted feature for {EntityName}"
            : "Design your own handcrafted page for {EntityName}";


        protected override string GetPageTitle() => "feature";
        protected override string GetBannerImage() => iThemeService.backgroundImage("images/pictures/11w.jpg");

        public override Task OnPageClicked((object? item, HiggsActionType action) args)
        {
            var (item, action) = args;
            switch (type?.ToLowerInvariant())
            {
                case "feature":
                    if (item is FeaturePageResponse page)
                    {
                        switch (action)
                        {
                            case HiggsActionType.View:
                            case HiggsActionType.Edit:
                                base.PageNavigator.NavigateWithPayload("/studio/page", page, "selected-page");
                                break;
                            case HiggsActionType.Create:
                                Console.WriteLine("Create new page action");
                                break;
                            case HiggsActionType.Delete:
                                Console.WriteLine($"Deleting page {page.PageTitle}");
                                break;
                        }
                    }
                    break;
                case "section":
                    if (item is PageSectionResponse Section)
                    {
                        switch (action)
                        {
                            case HiggsActionType.View:
                            case HiggsActionType.Edit:
                                base.PageNavigator.NavigateWithPayload("/pagedetails", Section, "selected-pagedetail");
                                break;
                            case HiggsActionType.Create:
                                Console.WriteLine("Create new page action");
                                break;
                           
                            case HiggsActionType.Delete:
                                Console.WriteLine($"Deleting page {Section.PageTitle}");
                                break;
                        }
                    }
                    break;
            }
            return Task.CompletedTask;
        }
    }
}
