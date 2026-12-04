# Role Selection Feature - Implementation Documentation

## Overview
This feature adds a role selection page after the GetStarted carousel, allowing users to choose their partner type (Field Partner, Apartment Partner, or Brand Partner) before proceeding to login/registration.

## Files Created

### 1. **Higgs.Blazor.Library\Higgs.Blazor\Models\RoleOption.cs**
- Model class representing a role option
- Properties: Role, Title, Description, IconPath, IconClass, IsEnabled

### 2. **Higgs.Blazor.Library\Higgs.Blazor\Components\Platform\Mobile\Identity\HiggsRoleSelection.razor**
- Reusable Blazor component for role selection UI
- Supports product-specific theming via `ProductType` parameter
- Features:
  - Back button support
  - Logo support
  - Customizable header and description
  - Role cards with icons
  - Background image support
  - Event callbacks for role selection and back navigation

### 3. **Higgs.Blazor.Library\Higgs.Blazor\Components\Platform\Mobile\Identity\HiggsRoleSelection.razor.css**
- Scoped CSS styles for the role selection component
- Includes:
  - Default theme (purple gradient)
  - Konnect theme (peach/coral gradient with glassmorphism)
  - Responsive design (mobile-first)
  - Hover effects and transitions

## Files Modified

### 1. **Higgs.Blazor.Library\Higgs.Blazor\Common\GlobalEnum.cs**
Added:
- `Konnect` to `Product` enum
- `RoleSelection` to `IdentityStage` enum
- New `PartnerRole` enum with values: None, FieldPartner, ApartmentPartner, BrandPartner

### 2. **Higgs.Blazor.Library\Higgs.Blazor\Components\Platform\Basic\ApplicationState.cs**
Added:
- `SelectedRole` property to `UserProfile` class (type: `PartnerRole`, default: `PartnerRole.None`)

### 3. **Higgs.Blazor.Library\Higgs.Blazor\Components\Platform\Mobile\Identity\HiggsIdentityForm.razor**
Added:
- Rendering logic for `RoleSelection` stage
- Parameters: `RoleOptions`, `ProductType`, `RoleSelectionTitle`, `RoleSelectionDescription`, `RoleSelectionBackgroundImage`, `ShowRoleSelectionBackButton`
- Event callback: `OnRoleSelectedAction`
- Helper methods: `HandleRoleSelected`, `HandleBackToGetStarted`
- Updated `ShouldRenderIdentityMethod` to exclude `RoleSelection` stage

### 4. **Products\KonnectIN\DoWhatta.Web.Products.KonnetIN\Pages\Features\User\Login.razor.cs**
Added:
- `IsRoleSelection` boolean property
- `RoleOptions` list property
- `LoadRoleOptions()` method to define role options with icons and descriptions
- `OnRoleSelectedHandler()` method to handle role selection and navigate to login
- Updated `OnActionHandler()` to show role selection after GetStarted
- Updated `OnInitializedAsync()` to initialize role options

### 5. **Products\KonnectIN\DoWhatta.Web.Products.KonnetIN\Pages\Features\User\Login.razor**
Added:
- Conditional rendering for `IsRoleSelection` stage
- Configured `HiggsIdentityForm` with role selection parameters
- Set `ProductType` to `Product.Konnect` for Konnect-specific theming

## Usage Flow

1. **GetStarted** → User views 6 carousel slides
2. **RoleSelection** → User selects partner role (Field/Apartment/Brand)
3. **Login** → User proceeds to login/registration

## Theming

### Default Theme
- Purple gradient background
- White text
- Frosted glass cards with backdrop blur
- Semi-transparent elements

### Konnect Theme (Product.Konnect)
- Peach/coral gradient background
- Dark text (#2d2d2d)
- White cards with glassmorphism effect
- Orange gradient on role icons
- Warm, inviting color palette matching brand identity

## Customization for Other Products

To use this feature in another product:

1. **Define role options** in your Login component:
```csharp
RoleOptions = new List<RoleOption>
{
    new RoleOption
    {
        Role = PartnerRole.YourRole,
        Title = "Your Title",
        Description = "Your description",
        IconPath = "path/to/icon.png",
        IsEnabled = true
    }
};
```

2. **Add RoleSelection stage** to your Login.razor:
```razor
@if (IsRoleSelection)
{
    <HiggsIdentityForm Stage="@IdentityStage.RoleSelection"
                       RoleOptions="@RoleOptions"
                       ProductType="Product.YourProduct"  <!-- Change this -->
                       RoleSelectionTitle="Your Title"
                       RoleSelectionDescription="Your Description"
                       OnFormActionEvents="@OnActionHandler"
                       OnRoleSelectedAction="@OnRoleSelectedHandler" />
}
```

3. **Add custom theme** in HiggsRoleSelection.razor.css:
```css
.yourproduct-theme {
    background: your-gradient;
    color: your-color;
}

.yourproduct-card {
    background: your-card-style;
    /* ... */
}
```

4. **Update GetProductClass()** in HiggsRoleSelection.razor:
```csharp
private string GetProductClass()
{
    return ProductType switch
    {
        Product.Konnect => "konnect-theme",
        Product.YourProduct => "yourproduct-theme",
        _ => "default-theme"
    };
}
```

## Assets Required

Place the following assets in your product's wwwroot folder:

### Icons (60x60px recommended):
- `wwwroot/images/icons/field-partner-icon.png`
- `wwwroot/images/icons/apartment-partner-icon.png`
- `wwwroot/images/icons/brand-partner-icon.png`

### Background Image:
- `wwwroot/images/pictures/Konnect_role_background.png` (1080x1920px or similar)

## Event Handlers

### OnActionHandler
Handles navigation between identity stages (GetStarted → RoleSelection)

### OnRoleSelectedHandler
Handles role selection and navigation to login:
```csharp
private async Task OnRoleSelectedHandler((IdentityStage, ApplicationState, PartnerRole) args)
{
    var (identityStage, updatedState, selectedRole) = args;
    AppState.UserProfile.SelectedRole = selectedRole;
    // Navigate to login or customize based on role
}
```

## Accessing Selected Role

The selected role is stored in `ApplicationState.UserProfile.SelectedRole` and can be accessed throughout the application:

```csharp
var selectedRole = AppState.UserProfile.SelectedRole;

switch (selectedRole)
{
    case PartnerRole.FieldPartner:
        // Handle field partner logic
        break;
    case PartnerRole.ApartmentPartner:
        // Handle apartment partner logic
        break;
    case PartnerRole.BrandPartner:
        // Handle brand partner logic
        break;
}
```

## Best Practices

1. **Reusability**: Always define role options in Higgs.Blazor for consistency
2. **Product Theming**: Use the ProductType parameter to apply product-specific styles
3. **Icon Design**: Use consistent icon sizes (60x60px) and styles
4. **Accessibility**: Ensure proper color contrast and keyboard navigation
5. **Responsive**: Test on multiple screen sizes
6. **State Management**: Store selected role in ApplicationState for global access

## Testing Checklist

- [ ] GetStarted carousel displays all 6 slides
- [ ] Click "Get Started" on 6th slide → Role selection page appears
- [ ] All 3 role cards display with correct icons and text
- [ ] Back button returns to GetStarted
- [ ] Clicking each role card navigates to login
- [ ] Selected role is stored in `AppState.UserProfile.SelectedRole`
- [ ] Konnect theme applies correctly
- [ ] Responsive design works on mobile and desktop
- [ ] Build succeeds without errors

## Future Enhancements

1. **Role-specific flows**: Different login/registration flows per role
2. **API integration**: Load role options from backend
3. **Analytics**: Track which roles are selected most
4. **A/B testing**: Test different role descriptions
5. **Animation**: Add transitions between stages
6. **Localization**: Support multiple languages

---

**Last Updated**: Today  
**Status**: ✅ Implemented and Build Successful
