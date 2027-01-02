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
using Higgs.Blazor.Models;
using DoWhatta.Web.Products.KonnetIN.Models;

namespace DoWhatta.Web.Products.KonnetIN.Pages.Features.User
{
    public partial class Login : HiggsPageActionBase<UserResponse>
    {
        [Inject] protected DoWhatta.Web.Platform.Service.Runtime.IRuntimeSession RuntimeSession { get; set; } = default!;
        [Inject] protected DoWhatta.Web.Platform.Service.Runtime.IPublicRuntime PublicRuntime { get; set; } = default!;
        [Inject] protected Higgs.Blazor.Foundation.Authentication.SignIn.ISignInService SignIn { get; set; } = default!;
        [Inject] protected Microsoft.Extensions.Logging.ILogger<Login> Logger { get; set; } = default!;

        [Inject] protected DoWhatta.Web.Platform.Service.Runtime.IGoogleSignIn Google { get; set; } = default!;

        /// <summary>Google client id when the API has Google sign-in on; the button shows only then.</summary>
        protected string? GoogleClientId { get; set; }
        protected string? GoogleError { get; set; }

        private async Task LoadGoogleAsync()
        {
            try { GoogleClientId = await Google.GetClientIdAsync(); }
            catch (Exception ex) { Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(Logger, ex, "Could not read the Google sign-in setting"); }
        }

        protected async Task OnGoogleCredentialAsync(string credential)
        {
            GoogleError = await Google.SignInAsync(credential);
            if (GoogleError is null) await LandAfterSignInAsync();
            await InvokeAsync(StateHasChanged);
        }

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
        protected bool IsRoleSelection { get; set; }
        protected bool IsFieldPartnerRegistration { get; set; }
        protected AppView AppView { get; set; } = AppView.Login;
        protected ApplicationState AppState { get; set; } = new ApplicationState();
        public bool IsShowLogin { get; set; } = true;
        public TokenRequestModel Tenant { get; set; } = new TokenRequestModel();
        public UserResponse UserResponseDTO { get; set; }

        // Carousel slides for GetStarted section
        protected List<GetStartedSlide> GetStartedSlides { get; set; }

        // Role options for partner selection
        protected List<RoleOption> RoleOptions { get; set; }

        // Field Partner registration properties
        protected FieldPartnerRegistrationData FieldPartnerData { get; set; } = new FieldPartnerRegistrationData();
        protected IdentityStage CurrentRegistrationStage { get; set; } = IdentityStage.MobileEntry;
        protected List<VehicleOption> VehicleOptions { get; set; }
        protected List<CityOption> CityOptions { get; set; }
        protected List<DocumentUploadItem> DocumentsToUpload { get; set; }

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

        /// <summary>
        /// Load GetStarted slides from API
        /// TODO: Replace with actual API call when backend is ready
        /// </summary>
        private async Task<List<GetStartedSlide>> LoadGetStartedSlidesFromAPI()
        {
            // TODO: Implement API call to fetch slides
            // Example: var slides = await HttpServiceClient.Get<List<GetStartedSlide>>("/api/getstarted/slides");

            // Define slides with proper image names
            var slides = new List<GetStartedSlide>
            {
                new GetStartedSlide
                {
                    Order = 1,
                    Title = "Welcome to<br/><span class='brand-name'>KONNET</span>",
                    Description = "Connecting Brands with Real People",
                    BackgroundImage = iThemeService.backgroundImage("images/pictures/Konnect_getstarted_1.png"),
                    ButtonText = "Next",
                    IsActive = true
                },
                new GetStartedSlide
                {
                    Order = 2,
                    Title = "Promote Your<br/>Brand Locally",
                    Description = "Reach people in apartments, schools & local communities",
                    BackgroundImage = iThemeService.backgroundImage("images/pictures/Konnect_getstarted_2.png"),
                    ButtonText = "Next",
                    IsActive = true
                },
                new GetStartedSlide
                {
                    Order = 3,
                    Title = "List Your<br/>Space",
                    Description = "Apartments, schools & restaurants can host promotions",
                    BackgroundImage = iThemeService.backgroundImage("images/pictures/Konnect_getstarted_3.png"),
                    ButtonText = "Next",
                    IsActive = true
                },
                new GetStartedSlide
                {
                    Order = 4,
                    Title = "Simple &<br/>Powerful",
                    Description = "Brands create campaigns → Places host → People engage",
                    BackgroundImage = iThemeService.backgroundImage("images/pictures/Konnect_getstarted_4.png"),
                    ButtonText = "Next",
                    IsActive = true
                },
                new GetStartedSlide
                {
                    Order = 5,
                    Title = "Start Connecting",
                    Description = "Grow your brand or earn from your space",
                    BackgroundImage = iThemeService.backgroundImage("images/pictures/Konnect_getstarted_5.png"),
                    ButtonText = "Get Started",
                    IsActive = true
                },
                 new GetStartedSlide
                {
                    Order = 6,
                    Title = "Join as a Partner",
                    Description = "Choose your role — Field, Apartment, or Brand Partner",
                    BackgroundImage = iThemeService.backgroundImage("images/pictures/Konnect_getstarted_6.png"),
                    ButtonText = "Login / Register",
                    IsActive = true
                }
            };

            // Debug: Log the first slide's background image value
            if (slides.Any())
            {
                Console.WriteLine($"Slide 1 Background Image CSS: {slides[0].BackgroundImage}");
            }

            return slides;
        }

        /// <summary>
        /// Load role options for partner selection
        /// </summary>
        private List<RoleOption> LoadRoleOptions()
        {
            var roleOptions = new List<RoleOption>
            {
                new RoleOption
                {
                    Role = PartnerRole.FieldPartner,
                    Title = "Field Partner",
                    Description = "Work on the ground and connect with local places",
                    IconClass = "fa fa-user-tie fa-2x",
                    IsEnabled = true
                },
                new RoleOption
                {
                    Role = PartnerRole.ApartmentPartner,
                    Title = "Apartment Partner",
                    Description = "List your apartment or society to host promotions",
                    IconClass = "fa fa-building fa-2x",
                    IsEnabled = true
                },
                new RoleOption
                {
                    Role = PartnerRole.BrandPartner,
                    Title = "Brand Partner",
                    Description = "Create campaigns and promote your brand locally",
                    IconClass = "fa fa-bullhorn fa-2x",
                    IsEnabled = true
                }
            };

            return roleOptions;
        }

        /// <summary>
        /// Load vehicle options for Field Partner registration
        /// </summary>
        private List<VehicleOption> LoadVehicleOptions()
        {
            return new List<VehicleOption>
            {
                new VehicleOption
                {
                    Type = VehicleType.Bike,
                    Title = "Bike",
                    Description = "Driving license required",
                    IconClass = "fas fa-motorcycle",
                    RequiresDrivingLicense = true,
                    IsEnabled = true
                },
                new VehicleOption
                {
                    Type = VehicleType.ElectricBike,
                    Title = "Electric Bike",
                    Description = "",
                    IconClass = "fas fa-charging-station",
                    RequiresDrivingLicense = false,
                    IsEnabled = true
                },
                new VehicleOption
                {
                    Type = VehicleType.NoVehicle,
                    Title = "No Vehicle",
                    Description = "",
                    IconClass = "fas fa-times-circle",
                    RequiresDrivingLicense = false,
                    IsEnabled = true
                }
            };
        }

        /// <summary>
        /// Load city options for Field Partner registration
        /// </summary>
        private List<CityOption> LoadCityOptions()
        {
            return new List<CityOption>
            {
                new CityOption { Name = "Madurai", IsCustomEntry = false, IsEnabled = true },
                new CityOption { Name = "Mumbai", IsCustomEntry = false, IsEnabled = true },
                new CityOption { Name = "Indore", IsCustomEntry = false, IsEnabled = true },
                new CityOption { Name = "Chennai", IsCustomEntry = false, IsEnabled = true },
                new CityOption { Name = "Other", IsCustomEntry = true, IsEnabled = true }
            };
        }

        /// <summary>
        /// Load documents required for Field Partner registration
        /// </summary>
        private List<DocumentUploadItem> LoadRequiredDocuments(VehicleType vehicleType)
        {
            var documents = new List<DocumentUploadItem>
            {
                new DocumentUploadItem
                {
                    DocumentType = "PAN",
                    Title = "PAN Card",
                    Description = "Driving license required",
                    IconClass = "fas fa-id-card",
                    IsRequired = true,
                    RequiresDrivingLicense = vehicleType == VehicleType.Bike
                },
                new DocumentUploadItem
                {
                    DocumentType = "Photo",
                    Title = "Upload Photo",
                    Description = "Clear photo required",
                    IconClass = "fas fa-camera",
                    IsRequired = true,
                    RequiresDrivingLicense = false
                }
            };

            return documents;
        }

        #endregion Private Methods

        protected async override Task OnInitializedAsync()
        {
            SetAppServiceSettings();
            AppState = new ApplicationState();
            AppState.UserProfile = new UserProfile();

            await LoadGoogleAsync();

            // Load GetStarted slides from API
            GetStartedSlides = await LoadGetStartedSlidesFromAPI();

            // Load role options for partner selection
            RoleOptions = LoadRoleOptions();

            // Load Field Partner registration options
            VehicleOptions = LoadVehicleOptions();
            CityOptions = LoadCityOptions();

            IsGetStarted = false;
            IsLogin = true;
            IsPassword = false;
            IsRoleSelection = false;
            IsFieldPartnerRegistration = false;

            await base.OnInitializedAsync();
        }

        protected override void SetAppSettings()
        {
            // your custom settings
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

            // "Register" opens the product's published sign-up flow (the page whose screen has "start": true) when it
            // has one; otherwise the sign-up below.
            if (identityStage == IdentityStage.Register
                && DoWhatta.Web.Platform.Service.Runtime.RuntimeScreen.StartRoute(await PublicRuntime.GetAsync("Mobile")) is { } start)
            {
                PageNavigator.NavigateTo("/app/" + start, forceLoad: false);
                return;
            }
            IsLogin = IsPassword = IsRegister = IsVerify = IsSetPassword = IsLocation = IsGetStarted = IsRoleSelection = false;

            switch (identityStage)
            {
                case IdentityStage.GetStarted:
                    // After GetStarted slides, show role selection
                    IsGetStarted = false;
                    IsRoleSelection = true;
                    break;

                case IdentityStage.RoleSelection:
                    // Handled by OnRoleSelectedHandler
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
                    IsGetStarted = true;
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
        /// Partners sign up with a texted code and never set a password, so the password step offers a code instead:
        /// the published sign-in steps (mobile, then code) sign an existing account in. Role isn't asked: it only
        /// matters for a number with no account, which the server then answers with "choose a role to sign up".
        /// </summary>
        private Task OnSignInWithCodeHandler((IdentityStage, ApplicationState) args)
        {
            PageNavigator.NavigateTo("/app/onboarding/mobile", forceLoad: false);
            return Task.CompletedTask;
        }

        private async Task OnRoleSelectedHandler((IdentityStage, ApplicationState, PartnerRole) args)
        {
            var (identityStage, updatedState, selectedRole) = args;

            AppState = updatedState;
            AppState.UserProfile.SelectedRole = selectedRole;

            // Hide all stages
            IsLogin = IsPassword = IsRegister = IsVerify = IsSetPassword = IsLocation = IsGetStarted = IsRoleSelection = IsFieldPartnerRegistration = false;

            // Navigate based on selected role
            switch (selectedRole)
            {
                case PartnerRole.FieldPartner:
                    // Start Field Partner registration flow
                    IsFieldPartnerRegistration = true;
                    CurrentRegistrationStage = IdentityStage.MobileEntry;
                    FieldPartnerData = new FieldPartnerRegistrationData();
                    DocumentsToUpload = LoadRequiredDocuments(VehicleType.None);
                    break;

                case PartnerRole.ApartmentPartner:
                    // Navigate to login for now, can be customized later
                    IsLogin = true;
                    break;

                case PartnerRole.BrandPartner:
                    // Navigate to login for now, can be customized later
                    IsLogin = true;
                    break;

                default:
                    IsLogin = true;
                    break;
            }

            await InvokeAsync(StateHasChanged);
        }

        private async Task OnFieldPartnerStageChangedHandler((IdentityStage, FieldPartnerRegistrationData) args)
        {
            var (stage, data) = args;

            CurrentRegistrationStage = stage;
            FieldPartnerData = data;

            // Update documents based on vehicle selection if moving to document upload
            if (stage == IdentityStage.DocumentUpload)
            {
                DocumentsToUpload = LoadRequiredDocuments(data.SelectedVehicle);
            }

            await InvokeAsync(StateHasChanged);
        }

        private async Task OnFieldPartnerRegistrationCompleteHandler(FieldPartnerRegistrationData data)
        {
            try
            {
                // Save registration data
                FieldPartnerData = data;
                AppState.UserProfile.PhoneNumber = data.MobileNumber;

                // TODO: Call API to complete registration
                // var result = await HttpServiceClient.Post<RegistrationResponse>("/api/fieldpartner/register", data);

                // Navigate to login or dashboard
                IsFieldPartnerRegistration = false;
                IsLogin = true;

                await InvokeAsync(StateHasChanged);
            }
            catch (Exception ex)
            {
                // Handle error
                Console.WriteLine($"Registration error: {ex.Message}");
            }
        }

        private async Task OnFieldPartnerBackHandler()
        {
            // Go back to role selection
            IsFieldPartnerRegistration = false;
            IsRoleSelection = true;
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Signs in with the shared sign-in flow: shows "Signing in..." while waiting and a message when the
        /// password is wrong or the server can't be reached.
        /// </summary>
        /// <summary>
        /// Land where the published metadata says (context landing, role landing, first menu page); "No access" when the user has
        /// no page; the shared problem screen when the metadata can't load. Navigate without forceLoad to preserve in-memory context.
        /// </summary>
        private async Task LandAfterSignInAsync()
        {
            RuntimeSession.Reset();
            var view = await RuntimeSession.EnsureLoadedAsync("Mobile");
            var target = view != null
                ? view.LandingRoute is { } landing ? $"/app/{landing}" : "/no-access"
                : DoWhatta.Web.Platform.Service.Runtime.RuntimeFailure.PathFor(
                    RuntimeSession.ErrorOf("Mobile")?.Kind ?? DoWhatta.Web.Platform.Service.Runtime.RuntimeFailureKind.ServerError, "/app");
            PageNavigator.NavigateTo(target, forceLoad: false);
        }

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

                await LandAfterSignInAsync();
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



