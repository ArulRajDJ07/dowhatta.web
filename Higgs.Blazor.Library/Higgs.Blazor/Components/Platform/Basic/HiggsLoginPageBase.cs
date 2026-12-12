using System;
using System.Threading.Tasks;
using Higgs.Blazor.Common;
using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Basic;
using Higgs.Blazor.Foundation.Model;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Foundation.Session.Storage;
using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Components.Platform.Basic
{
    /// <summary>
    /// Base class for login pages across all products. 
    /// Provides common authentication flow, state management, and navigation logic.
    /// </summary>
    /// <typeparam name="TResponse">The type of user response DTO</typeparam>
    public abstract class HiggsLoginPageBase<TResponse> : HiggsPageActionBase<TResponse>
    {
        #region Injected Services
        [Inject] protected ITokenService TokenService { get; set; } = default!;
        [Inject] protected IBrowserService BrowserService { get; set; } = default!;
        [Inject] protected IDoWhattaContextService AppContextService { get; set; } = default!;
        [Inject] protected Higgs.Blazor.Foundation.Authentication.SignIn.ISignInService SignIn { get; set; } = default!;
        #endregion

        /// <summary>True while the sign-in request runs (pass to HiggsIdentityForm IsBusy).</summary>
        protected bool IsSigningIn { get; set; }
        /// <summary>Why the last sign-in failed (pass to HiggsIdentityForm ErrorMessage).</summary>
        protected string? SignInError { get; set; }

        #region Properties
        protected bool IsGetStarted { get; set; }
        protected bool IsRegister { get; set; }
        protected bool IsPassword { get; set; }
        protected bool IsLogin { get; set; }
        protected bool IsVerify { get; set; }
        protected bool IsLocation { get; set; }
        protected bool IsSetPassword { get; set; }
        protected AppView AppView { get; set; } = AppView.Login;
        protected ApplicationState AppState { get; set; } = new ApplicationState();
        public bool IsShowLogin { get; set; } = true;
        public TokenRequestModel Tenant { get; set; } = new TokenRequestModel();
        public TResponse UserResponseDTO { get; set; }

        protected bool _isLoading;
        protected readonly string _loadingText = "Please wait....!";
        #endregion

        #region Lifecycle Methods
        protected override async Task OnInitializedAsync()
        {
            SetAppServiceSettings();
            AppState = new ApplicationState();
            AppState.UserProfile = new UserProfile();
            IsGetStarted = true;
            IsLogin = false;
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

        protected override async Task OnParametersSetAsync()
        {
            await HandleQueryParameters();
            await base.OnParametersSetAsync();
        }
        #endregion

        #region Virtual/Abstract Methods
        /// <summary>
        /// Sets up service settings (BaseUrl, TokenUrl, etc.) from configuration.
        /// Override this in product-specific implementations to use their ServiceSettings.
        /// </summary>
        protected abstract void SetAppServiceSettings();

        /// <summary>
        /// Handles product-specific query parameters for authentication flows.
        /// Override to add custom parameter handling (e.g., ClientID, email, module).
        /// </summary>
        protected virtual Task HandleQueryParameters()
        {
            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets the redirect URL after successful login.
        /// Default is "/home", override for product-specific routes.
        /// </summary>
        protected virtual string GetPostLoginRoute() => "/home";

        /// <summary>
        /// Gets the error route for navigation on login failures.
        /// Default is "/Error", override for product-specific error handling.
        /// </summary>
        protected virtual string GetErrorRoute() => "/Error";

        /// <summary>
        /// Called before sign-in to allow product-specific validation or preprocessing.
        /// Return false to cancel sign-in.
        /// </summary>
        protected virtual Task<bool> OnBeforeSignIn(ApplicationState state)
        {
            return Task.FromResult(true);
        }

        /// <summary>
        /// Called after successful sign-in to allow product-specific post-processing.
        /// </summary>
        protected virtual Task OnAfterSignIn(TokenModel token, ApplicationState state)
        {
            return Task.CompletedTask;
        }
        #endregion

        #region Protected Methods
        /// <summary>
        /// Handles identity stage transitions and updates the UI accordingly.
        /// </summary>
        protected async Task OnActionHandler((IdentityStage, ApplicationState) args)
        {
            var (identityStage, updatedState) = args;

            AppState = updatedState;
            IsLogin = IsPassword = IsRegister = IsVerify = IsSetPassword = IsLocation = IsGetStarted = false;

            switch (identityStage)
            {
                case IdentityStage.GetStarted:
                    IsLogin = true;
                    break;

                case IdentityStage.Login:
                    IsLogin = false;
                    IsPassword = true;
                    break;

                case IdentityStage.Password:
                    IsPassword = true;
                    await SignInClickedHandler(AppState);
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

        /// <summary>
        /// Handles the sign-in process: validates credentials, acquires token, saves user info, and navigates.
        /// </summary>
        protected async Task SignInClickedHandler(ApplicationState state)
        {
            if (IsSigningIn) return;
            IsSigningIn = true;
            SignInError = null;
            await InvokeAsync(StateHasChanged);
            try
            {
                // Allow product-specific pre-sign-in logic
                if (!await OnBeforeSignIn(state))
                    return;

                // Shared flow: requests the token and saves the session (context + browser storage)
                var result = await SignIn.SignInAsync(Tenant, state.UserProfile.PhoneNumber, state.UserProfile.Password);
                if (!result.Succeeded || result.Token == null)
                {
                    SignInError = result.Message;
                    return;
                }

                // Allow product-specific post-sign-in logic
                await OnAfterSignIn(result.Token, state);

                // Navigate without forceLoad to preserve in-memory context
                PageNavigator.NavigateTo(GetPostLoginRoute(), forceLoad: false);
            }
            catch (Exception ex)
            {
                SignInError = "Something went wrong while signing in. Please try again.";
                await HandleSignInError(ex, state);
            }
            finally
            {
                IsSigningIn = false;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Handles unexpected errors during sign-in (SignInError is already set). Override to log or customise.
        /// </summary>
        protected virtual Task HandleSignInError(Exception ex, ApplicationState state)
        {
            return Task.CompletedTask;
        }
        #endregion
    }
}
