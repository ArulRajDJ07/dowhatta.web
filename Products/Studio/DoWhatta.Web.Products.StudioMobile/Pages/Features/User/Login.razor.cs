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
        [Inject] protected Higgs.Blazor.Foundation.Authentication.SignIn.ISignInService SignIn { get; set; } = default!;
        [Inject] protected Microsoft.Extensions.Logging.ILogger<Login> Logger { get; set; } = default!;

        /// <summary>True while the sign-in request runs.</summary>
        protected bool IsSigningIn { get; set; }
        /// <summary>Why the last sign-in failed, shown under the password field.</summary>
        protected string? SignInError { get; set; }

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
                    SignInError = null;
                    break;

                case IdentityStage.Password:
                    IsPassword = true;
                    await SignInAsync();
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

        /// <summary>Shared sign-in flow with "Signing in..." and a message on failure.</summary>
        private async Task SignInAsync()
        {
            if (IsSigningIn) return;
            IsSigningIn = true;
            SignInError = null;
            await InvokeAsync(StateHasChanged);
            try
            {
                var result = await SignIn.SignInAsync(Tenant, AppState.UserProfile.PhoneNumber, AppState.UserProfile.Password);
                if (!result.Succeeded)
                {
                    SignInError = result.Message;
                    return;
                }
                PageNavigator.NavigateTo("/home");
            }
            catch (Exception ex)
            {
                Microsoft.Extensions.Logging.LoggerExtensions.LogError(Logger, ex, "Sign-in failed");
                SignInError = "Something went wrong while signing in. Please try again.";
            }
            finally
            {
                IsSigningIn = false;
                await InvokeAsync(StateHasChanged);
            }
        }
    }
}



