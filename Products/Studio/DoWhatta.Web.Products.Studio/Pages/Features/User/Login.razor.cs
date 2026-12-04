using DoWhatta.Platform.DTO;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Web.Products.Studio.Core.Interface;
using DoWhatta.Web.Products.Studio.Pages.Features.Dashboard;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Components.Platform.Basic;
using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Model;
using System;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.Studio.Pages.Features.User
{
    public partial class Login : HiggsPageActionBase<UserResponse>
    {
        protected bool IsGetStarted { get; set; }
        protected bool IsRegister { get; set; }
        protected bool IsPassword { get; set; }
        protected bool IsLogin { get; set; }
        protected bool IsVerify { get; set; }
        protected bool IsLocation { get; set; }
        protected bool IsSetPassword { get; set; }

        protected AppView AppView { get; set; } = AppView.Login;
        protected ApplicationState AppState { get; set; }

        public TokenRequestModel Tenant { get; set; }

        protected bool ShowAlert { get; set; } = false;
        protected string AlertMessage { get; set; } = "You’ll need to log in first.";

        private bool _isLoading;

        private void SetAppServiceSettings()
        {
            Tenant = new TokenRequestModel
            {
                DefaultAccessTokenScopes = ServiceSettings.TokenUrl,
                TenantURL = ServiceSettings.BaseUrl,
                BaseUrl = ServiceSettings.BaseUrl,
                TokenUrl = ServiceSettings.TokenUrl,
                RefreshTokenUrl = ServiceSettings.RefreshTokenUrl
            };
        }

        protected override async Task OnInitializedAsync()
        {
            SetAppServiceSettings();
            AppState = new ApplicationState();
            AppState.UserProfile = new UserProfile();
            IsLogin = true;
            IsPassword = false;

            await base.OnInitializedAsync();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                _isLoading = false;
                await InvokeAsync(StateHasChanged);
            }

            await base.OnAfterRenderAsync(firstRender);
        }

        private async Task OnActionHandler((IdentityStage, ApplicationState) args)
        {
            var (identityStage, updatedState) = args;

            AppState = updatedState;

            IsLogin = IsPassword = IsRegister = IsVerify = IsSetPassword = IsLocation = IsGetStarted = false;
            ShowAlert = false;

            switch (identityStage)
            {
                case IdentityStage.Login:
                    if (string.IsNullOrWhiteSpace(AppState?.UserProfile?.PhoneNumber))
                    {
                        AlertMessage = "Email is required to continue.";
                        ShowAlert = true;
                        IsLogin = true;
                        break;
                    }

                    IsPassword = true;
                    break;

                case IdentityStage.Password:
                    if (string.IsNullOrWhiteSpace(AppState?.UserProfile?.Password))
                    {
                        AlertMessage = "Password is required.";
                        ShowAlert = true;
                        IsPassword = true;
                        break;
                    }

                    IsPassword = true;
                    await SignInClickedHandler(AppState);
                    break;

                case IdentityStage.Verify:
                    IsVerify = true;
                    break;

                case IdentityStage.Register:
                    IsRegister = true;
                    break;

                case IdentityStage.SetPassword:
                    IsSetPassword = true;
                    break;

                default:
                    IsLogin = true;
                    break;
            }

            await InvokeAsync(StateHasChanged);
        }

        private async Task SignInClickedHandler(ApplicationState state)
        {

            try
            {
                if (string.IsNullOrEmpty(AppState.UserProfile.PhoneNumber)
                    || string.IsNullOrEmpty(AppState.UserProfile.Password)) return;
                var acquireToken = new AcquireTokenDTO { PhoneNumber = AppState.UserProfile.PhoneNumber, Password = AppState.UserProfile.Password };
                var token = await TokenService.GetToken(Tenant, acquireToken);
                if (token == null)
                {
                    if (AppContextService.Current.RenderFromBuiltInConsole == true)
                        PageNavigator.NavigateTo("/Error");
                    else
                        return;
                }

                // Save user info first - this sets both AppContextService.Current AND browser storage
                var userData = new UserModel
                {
                    Email = AppState.UserProfile.PhoneNumber,
                    Tenant = Tenant
                };
                await BrowserService.SaveUserInfo(token, AppState.UserProfile.PhoneNumber, userData);

                // Navigate without forceLoad to preserve in-memory context
                PageNavigator.NavigateTo("/home", forceLoad: false);

            }
            catch (Exception ex)
            {

            }
        }
    }
}
