# Field Partner Registration Component

## Overview
The Field Partner Registration component is a reusable, multi-step registration flow for field partners in the Konnect platform. It provides a complete user journey from mobile entry to document upload.

## Component Structure

### Main Component
- **HiggsFieldPartnerRegistration**: The main container component that orchestrates the registration flow

### Step Components
1. **HiggsMobileEntry**: Collects and validates the partner's mobile number
2. **HiggsOTPVerification**: Verifies the mobile number via OTP
3. **HiggsVehicleSelection**: Allows selection of vehicle type (Bike, Electric Bike, or No Vehicle)
4. **HiggsCitySelection**: Captures the partner's working city
5. **HiggsDocumentUpload**: Handles document uploads (PAN Card, Photo, etc.)
6. **HiggsRegistrationComplete**: Congratulations screen shown after successful registration

### Component Styling
Each component has its own dedicated CSS file for scoped styling:
- `HiggsMobileEntry.razor.css`
- `HiggsOTPVerification.razor.css`
- `HiggsVehicleSelection.razor.css`
- `HiggsCitySelection.razor.css`
- `HiggsDocumentUpload.razor.css`
- `HiggsRegistrationComplete.razor.css`

### Button Theming
All step components support button theming through the `ProductType` parameter:
- **Konnect Theme** (`Product.Konnect`): Maroon/brown color scheme (#8B2500)
- **Default Theme**: Dark gray color scheme (#2C2C2C)

Button classes automatically apply based on the product type:
- `.btn-konnect`: Primary button for Konnect product
- `.btn-default`: Primary button for default theme

## Usage

### Basic Implementation

```razor
@if (IsFieldPartnerRegistration)
{
    <HiggsFieldPartnerRegistration 
        RegistrationData="@FieldPartnerData"
        CurrentStage="@CurrentRegistrationStage"
        ProductType="Product.Konnect"
        BackgroundImage="@iThemeService.backgroundImage("images/pictures/Konnect_getstarted_10.png")"
        RegistrationTitle="Field Partner Registration"
        ShowBackButton="true"
        ShowStepIndicator="true"
        VehicleOptions="@VehicleOptions"
        CityOptions="@CityOptions"
        DocumentsToUpload="@DocumentsToUpload"
        OnStageChanged="@OnFieldPartnerStageChangedHandler"
        OnRegistrationComplete="@OnFieldPartnerRegistrationCompleteHandler"
        OnBackClicked="@OnFieldPartnerBackHandler" />
}
```

### Code-Behind Setup

```csharp
// Properties
protected FieldPartnerRegistrationData FieldPartnerData { get; set; } = new FieldPartnerRegistrationData();
protected IdentityStage CurrentRegistrationStage { get; set; } = IdentityStage.MobileEntry;
protected List<VehicleOption> VehicleOptions { get; set; }
protected List<CityOption> CityOptions { get; set; }
protected List<DocumentUploadItem> DocumentsToUpload { get; set; }

// Initialize data in OnInitializedAsync
protected override async Task OnInitializedAsync()
{
    VehicleOptions = LoadVehicleOptions();
    CityOptions = LoadCityOptions();
    DocumentsToUpload = LoadRequiredDocuments(VehicleType.None);
    
    await base.OnInitializedAsync();
}

// Load vehicle options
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
            IconClass = "fas fa-charging-station",
            RequiresDrivingLicense = false,
            IsEnabled = true
        },
        new VehicleOption
        {
            Type = VehicleType.NoVehicle,
            Title = "No Vehicle",
            IconClass = "fas fa-times-circle",
            RequiresDrivingLicense = false,
            IsEnabled = true
        }
    };
}

// Load city options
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

// Load required documents
private List<DocumentUploadItem> LoadRequiredDocuments(VehicleType vehicleType)
{
    return new List<DocumentUploadItem>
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
}

// Event handlers
private async Task OnFieldPartnerStageChangedHandler((IdentityStage, FieldPartnerRegistrationData) args)
{
    var (stage, data) = args;
    
    CurrentRegistrationStage = stage;
    FieldPartnerData = data;
    
    // Update documents based on vehicle selection
    if (stage == IdentityStage.DocumentUpload)
    {
        DocumentsToUpload = LoadRequiredDocuments(data.SelectedVehicle);
    }
    
    await InvokeAsync(StateHasChanged);
}

private async Task OnFieldPartnerRegistrationCompleteHandler(FieldPartnerRegistrationData data)
{
    // Save registration data
    FieldPartnerData = data;
    
    // Call API to complete registration
    // var result = await HttpServiceClient.Post<RegistrationResponse>("/api/fieldpartner/register", data);
    
    // Navigate to next screen
    await InvokeAsync(StateHasChanged);
}

private async Task OnFieldPartnerBackHandler()
{
    // Handle back navigation
    await InvokeAsync(StateHasChanged);
}
```

## Models

### FieldPartnerRegistrationData
```csharp
public class FieldPartnerRegistrationData
{
    public string MobileNumber { get; set; }
    public string OTP { get; set; }
    public VehicleType SelectedVehicle { get; set; }
    public string SelectedCity { get; set; }
    public string CustomCity { get; set; }
    public string PANCard { get; set; }
    public string PhotoPath { get; set; }
    public bool IsPANUploaded { get; set; }
    public bool IsPhotoUploaded { get; set; }
    public DateTime OTPSentTime { get; set; }
    public int OTPResendCount { get; set; }
}
```

### VehicleType Enum
```csharp
public enum VehicleType
{
    None,
    Bike,
    ElectricBike,
    NoVehicle
}
```

## Features

### 1. Mobile Entry
- Country code selector (default +91 for India)
- Mobile number validation (10 digits)
- Clean, user-friendly input interface

### 2. OTP Verification
- 6-digit OTP input
- Auto-focus on next input
- Resend OTP functionality with countdown timer
- Backspace navigation between inputs

### 3. Vehicle Selection
- Radio button selection
- Visual indication of requirements (driving license)
- Icon-based options

### 4. City Selection
- Predefined city options
- Custom city entry option
- Validation for custom entries

### 5. Document Upload
- Multiple document support
- File size validation (default 5MB)
- Visual upload status
- Conditional documents based on vehicle type

## Customization

### Theming
The component supports product-specific themes via the `ProductType` parameter:
- `Product.Konnect` - Konnect theme (warm brown tones)
- `Product.Joshbrains` - Default theme

### Background Images
Custom background images can be set via the `BackgroundImage` parameter. Use the theme service to generate the CSS:
```csharp
BackgroundImage="@iThemeService.backgroundImage("images/pictures/Konnect_getstarted_10.png")"
```

### Step Indicator
Enable/disable the progress indicator:
```razor
ShowStepIndicator="true"
```

## Identity Stages

The component uses the following `IdentityStage` values:
- `MobileEntry` - Initial mobile number entry
- `OTPVerification` - OTP verification
- `VehicleSelection` - Vehicle type selection
- `CitySelection` - City selection
- `DocumentUpload` - Document upload

## Integration with Role Selection

The Field Partner registration can be triggered after role selection:

```csharp
private async Task OnRoleSelectedHandler((IdentityStage, ApplicationState, PartnerRole) args)
{
    var (identityStage, updatedState, selectedRole) = args;
    
    switch (selectedRole)
    {
        case PartnerRole.FieldPartner:
            IsFieldPartnerRegistration = true;
            CurrentRegistrationStage = IdentityStage.MobileEntry;
            FieldPartnerData = new FieldPartnerRegistrationData();
            break;
        // Other cases...
    }
}
```

## File Structure

```
Higgs.Blazor/Components/Platform/Mobile/Identity/
├── HiggsFieldPartnerRegistration.razor
├── HiggsFieldPartnerRegistration.razor.css
├── HiggsMobileEntry.razor
├── HiggsOTPVerification.razor
├── HiggsVehicleSelection.razor
├── HiggsCitySelection.razor
└── HiggsDocumentUpload.razor

Higgs.Blazor/Models/
└── FieldPartnerRegistrationModels.cs
```

## Future Enhancements

1. **API Integration**: Connect to backend services for OTP sending and registration submission
2. **Validation Messages**: Enhanced error messages and field validation
3. **File Upload**: Actual file upload implementation with progress tracking
4. **Localization**: Multi-language support
5. **Accessibility**: ARIA labels and keyboard navigation improvements
