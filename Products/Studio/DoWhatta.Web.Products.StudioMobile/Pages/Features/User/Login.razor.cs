using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DoWhatta.Platform.DTO;
using DoWhatta.Platform.DTO.Features.User.Models;
using Microsoft.AspNetCore.Components;
using Higgs.Blazor.Components.Platform.Basic;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Extension;
using Higgs.Blazor.Foundation.Authentication.Token;

namespace DoWhatta.Web.Products.StudioMobile.Pages.Features.User
{
    public partial class Login : HiggsPageActionBase<UserResponse>
    {
        #region Properties
        protected bool IsGetStarted { get; set; }
        protected bool IsRegister { get; set; }
        protected bool IsPassword { get; set; }
        protected bool IsLogin { get; set; }
        protected bool IsVerify { get; set; }
        protected bool IsLocation { get; set; }
        protected bool IsSetPassword { get; set; }
        protected AppView AppView { get; set; }
        protected ApplicationState AppState { get; set; }
        public bool IsShowLogin { get; set; } = true;
        public TokenRequestModel Tenant { get; set; }
        public UserResponse UserResponseDTO { get; set; }

        private bool _isLoading;

        private readonly string _loadingText = "Please wait....!";

        #endregion Properties

        #region Private Methods

        private void SetAppServiceSettings()
        {
            try
            {
                Tenant = new TokenRequestModel();
                Tenant.DefaultAccessTokenScopes = ServiceSettings.TokenUrl;
                Tenant.TenantURL = ServiceSettings.BaseUrl;
                Tenant.BaseUrl = ServiceSettings.BaseUrl;
                Tenant.TokenUrl = ServiceSettings.TokenUrl;
                Tenant.RefreshTokenUrl = ServiceSettings.RefreshTokenUrl;
            }
            catch (Exception ex)
            {
            }
        }

        #endregion Private Methods

        protected async override Task OnInitializedAsync()
        {

            //SetinitiatedView();
            this.StateHasChanged();
        }

        protected override void SetAppSettings()
        {
            // your custom settings
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
                try
                {
                    SetAppServiceSettings();
                    AppState = new ApplicationState();
                    AppState.UserProfile = new UserProfile();
                    IsLogin = true;
                    IsPassword = false;
                }
                catch (Exception ex)
                {
                }
                finally
                {
                    _isLoading = false;

                    await InvokeAsync(StateHasChanged);
                }

            await base.OnAfterRenderAsync(firstRender);
        }

        protected async override Task OnParametersSetAsync()
        {
            var clientsecret = PageNavigator.GetQueryParameter("ClientID");
            var email = PageNavigator.GetQueryParameter("email");
            var module = PageNavigator.GetQueryParameter("module");

            if (!string.IsNullOrEmpty(clientsecret))
            {
                if (clientsecret == "dd7d793c-25f0-466b-ab00-813778c1a6a6")
                {
                    if (string.IsNullOrWhiteSpace(email))
                    {
                        base.PageNavigator.NavigateTo("/Error");
                    }
                    else
                    {
                        //EmailId = email; //"admin@c365connector.com";
                        //Password = "Welcome@123";
                        //IsShowLogin = false;
                        //AppContextService.Current.RenderFromBuiltInConsole = true;
                        //await BuiltInConsoleService.Render(new BuiltInCredential
                        //{ ClientID = EmailId, ClientSecret = Password });
                        //SetAppSettings();
                        //SignInClickedHandler(module);
                    }
                }

            }
            await base.OnParametersSetAsync();
        }


        private async Task OnActionHandler((IdentityStage, ApplicationState) args)
        {
            var (identityStage, updatedState) = args;

            AppState = updatedState;
            IsLogin = IsPassword = IsRegister = IsVerify = IsSetPassword = IsLocation = IsGetStarted = false;

            switch (identityStage)
            {
                case IdentityStage.GetStarted:
                    IsGetStarted = true;
                    break;

                case IdentityStage.Login:
                    IsLogin = false;
                    IsPassword = true;
                    break;

                case IdentityStage.Password:
                    IsPassword = true;
                    SignInClickedHandler(AppState);
                    break;

                case IdentityStage.Register:
                    IsRegister = true;
                    break;

                case IdentityStage.Verify:
                    IsVerify = true;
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

        private async void SignInClickedHandler(ApplicationState AppState)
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
                AppContextService.Current.Token = token.Token;
                AppContextService.Current.RefreshToken = token.RefreshToken;
                var userData = new UserModel
                {
                    Email = AppState.UserProfile.PhoneNumber,
                    Tenant = Tenant
                };
                await BrowserService.SaveUserInfo(token, AppState.UserProfile.PhoneNumber, userData);
                PageNavigator.NavigateTo("/home");

            }
            catch (Exception ex)
            {

            }
        }
    }
}



