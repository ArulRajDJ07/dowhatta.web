using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Page;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Foundation.Basic;
using Higgs.Blazor.Foundation.Extension;
using Higgs.Blazor.Foundation.Session;
using Microsoft.JSInterop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.KonnetIN.Pages.Features.Studio
{
    public partial class PageDetails : PageBase<PageSectionResponse, PageFieldResponse, FeaturePageResponse>
    {
        protected override FeaturePageResponse GetSelectedEntity()
            => base.PageNavigator.GetPayload<FeaturePageResponse>("selected-page", removeAfterRead: true);

        protected override async Task<List<PageSectionResponse>> GetParentListAsync(FeaturePageResponse selected)
            => await LicenseService.GetAllSectionbyPage(selected.Id);

        protected override async Task<List<PageFieldResponse>> GetChildListAsync(int parentId)
            => (await LicenseService.GetAllFieldbySection(parentId))?.ToList() ?? new List<PageFieldResponse>();

        protected override HiggsFormType GetFormType() => HiggsFormType.ListView;

        protected override string GetPageTypeName() => "page";
        protected override string GetParentDisplayField() => "PageTitle";
        protected override string GetChildDisplayField() => "FieldName";
        protected override string GetTitlePropertyName() => "Name";
        protected override string GetDescriptionTemplate() => "Design your own handcrafted page for {EntityName}";
        protected override string GetPageTitle() => SelectedEntity.PageTitle;
        protected override HiggsControlType GetPageControlType() => HiggsControlType.HiggsFormView;
        protected override string GetBannerImage() => iThemeService.backgroundImage("images/pictures/11w.jpg");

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


    }
}
