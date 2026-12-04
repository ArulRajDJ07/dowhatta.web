using DoWhatta.Platform.DTO.Features.FeaturePage.Models;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.DTO.Features.PageSections.Models;
using DoWhatta.Platform.DTO.Features.ProductFeatures.Models;
using DoWhatta.Platform.DTO.Features.Products.Models;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Web.Platform.HiggsBlazor.Builder.Provider;
using DoWhatta.Web.Platform.Service.Entitlement;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Theme;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.Page
{
    public abstract class PageBase<TParent, TChild, TSelected> : HiggsPageActionBase<UserResponse>
    {
        [Inject] public IHiggsPageControlDataFactoryProvider PageFactoryProvider { get; set; } = default!;
        [Inject] protected IJSRuntime JSRuntime { get; set; } = default!;

        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public TSelected SelectedEntity { get; set; } = default!;
        public HiggsPageControlData<TParent, TChild, TSelected> PageBuilder { get; set; } = default!;
        public List<TParent> ParentList { get; set; } = new();
        public List<TChild> ChildList { get; set; } = new();
        protected abstract HiggsFormType GetFormType();
        protected abstract HiggsControlType GetPageControlType();
        protected abstract Task<List<TParent>> GetParentListAsync(TSelected selected);
        protected abstract Task<List<TChild>> GetChildListAsync(int parentId);
        protected abstract string GetPageTypeName();
        protected abstract string GetParentDisplayField();
        protected abstract string GetChildDisplayField();
        protected abstract string GetTitlePropertyName();
        protected abstract string GetDescriptionTemplate();
        protected abstract string GetPageTitle();
        protected abstract string GetBannerImage();
        protected virtual TSelected GetSelectedEntity() => default!;

        protected override async Task OnInitializedAsync()
        {
            SelectedEntity = GetSelectedEntity();
            if (SelectedEntity != null)
            {
                await LoadPageData();
            }
        }

        private async Task LoadPageData()
        {
            ParentList = await GetParentListAsync(SelectedEntity);

            var factory = PageFactoryProvider.GetFactory(GetFormType());
            PageBuilder = factory.Create(
                GetPageControlType(),
                SelectedEntity,
                ParentList,
                ChildList,
                GetPageTitle(),
                GetPageTypeName(),
                GetTitlePropertyName(),
                GetDescriptionTemplate(),
                GetBannerImage()
            );

            PageBuilder.Parent.DisplayField = GetParentDisplayField();
            PageBuilder.Child.DisplayField = GetChildDisplayField();

            Title = PageBuilder.Layout.Banner.Name;
            Description = PageBuilder.Layout.Banner.Description;

            StateHasChanged();
        }

        public async Task OnParentToggledHandler(string parentId, bool expand)
        {
            if (int.TryParse(parentId, out var id) && expand)
            {
                ChildList = await GetChildListAsync(id);
                PageBuilder.Child.Data = ChildList;
                StateHasChanged();
            }
        }

        public virtual Task OnPageClicked((object? item, HiggsActionType action) args)
        {
            return Task.CompletedTask;
        }

        public virtual Task OnParentActionHandler(TSelected selected)
        {
            return Task.CompletedTask;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                await HideLoaderAsync();
            }
            await base.OnAfterRenderAsync(firstRender);
        }

        private async Task HideLoaderAsync()
        {
            try
            {
                await JSRuntime.InvokeVoidAsync("eval", @"
                    const loader = document.getElementById('app-loader');
                    if (loader && loader.style.display !== 'none') {
                        loader.style.animation = 'fadeOut 0.5s ease-out forwards';
                        setTimeout(() => {
                            loader.style.display = 'none';
                            loader.style.opacity = '0';
                            loader.style.visibility = 'hidden';
                        }, 500);
                    }
                ");
            }
            catch { }
        }
    }
}
