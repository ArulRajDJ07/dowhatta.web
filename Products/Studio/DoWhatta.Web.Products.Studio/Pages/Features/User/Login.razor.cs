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

        [Microsoft.AspNetCore.Components.Inject] protected DoWhatta.Web.Platform.Service.Runtime.IGoogleSignIn Google { get; set; } = default!;

        /// <summary>Google client id when the API has Google sign-in on; the button shows only then.</summary>
        protected string GoogleClientId { get; set; }
        protected string GoogleError { get; set; }

        protected async Task OnGoogleCredentialAsync(string credential)
        {
            // Same landing as the password sign-in; the API only lets an existing account in, and Studio pages still need the builder role.
            GoogleError = await Google.SignInAsync(credential);
            if (GoogleError is null) PageNavigator.NavigateTo("/home", forceLoad: false);
            await InvokeAsync(StateHasChanged);
        }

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
            try { GoogleClientId = await Google.GetClientIdAsync(); } catch (Exception) { }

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

        [Microsoft.AspNetCore.Components.Inject] protected Higgs.Blazor.Foundation.Authentication.SignIn.ISignInService SignIn { get; set; } = default!;

        /// <summary>True while the sign-in request runs.</summary>
        protected bool IsSigningIn { get; set; }
        /// <summary>Why the last sign-in failed, shown under the password field.</summary>
        protected string? SignInError { get; set; }

        /// <summary>Shared sign-in flow with "Signing in..." and a message on failure.</summary>
        private async Task SignInClickedHandler(ApplicationState state)
        {
            if (IsSigningIn) return;
            IsSigningIn = true;
            SignInError = null;
            await InvokeAsync(StateHasChanged);
            try
            {
                var result = await SignIn.SignInAsync(Tenant, state.UserProfile.PhoneNumber, state.UserProfile.Password);
                if (!result.Succeeded)
                {
                    SignInError = result.Message;
                    return;
                }
                // Navigate without forceLoad to preserve in-memory context
                PageNavigator.NavigateTo("/home", forceLoad: false);
            }
            catch (Exception)
            {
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
