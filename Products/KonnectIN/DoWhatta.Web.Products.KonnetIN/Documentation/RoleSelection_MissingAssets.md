# Missing Assets for Role Selection Feature

## Current Status

The Role Selection feature is currently using **temporary Font Awesome icons** and a **gradient background** instead of the designed assets.

## What's Been Implemented (Temporary)

### Icons (Font Awesome)
- **Field Partner**: `fa-user-tie` (person in business attire)
- **Apartment Partner**: `fa-building` (building icon)
- **Brand Partner**: `fa-bullhorn` (megaphone icon)

### Background
- Gradient: `linear-gradient(135deg, #ff9a76 0%, #fad0c4 100%)`
- Overlay: Semi-transparent white (25% opacity)

## What You Need to Create

### 1. Background Image

**File Path**: `Higgs.Blazor.Library\Higgs.Blazor.Theme\wwwroot\appthemes\mobile\images\pictures\Konnect_getstarted_7.png`

**Specifications**:
- Size: 1080x1920px (portrait orientation for mobile)
- Design: Sunset/golden hour street scene with people pointing up (as per mockup)
- Color Palette: Warm peach, coral, orange tones
- Format: PNG or JPG (optimized for web, < 500KB)
- Lighting: Warm, inviting, inspirational

**Design Notes**:
- Should complement frosted glass cards
- Should work with 25% white overlay
- People should be pointing upward (aspirational feel)
- Should convey community and connection

### 2. Role Icons

Create the following **colorful illustrated icons** and place them in:
`Higgs.Blazor.Library\Higgs.Blazor.Theme\wwwroot\appthemes\mobile\images\icons\`

#### field-partner-icon.png
- Size: 120x120px (2x for retina)
- Design: **Person outline with orange/coral briefcase**
- Style: Line art illustration with accent color
- Colors: Black outline + **#FF9A76** (coral) accent
- Background: Transparent
- Reference: Person icon with briefcase at bottom-right

#### apartment-partner-icon.png
- Size: 120x120px (2x for retina)
- Design: **Blue apartment building with door/window details**
- Style: Line art illustration
- Colors: **#4A90E2** (blue) with building details
- Background: Transparent
- Reference: Multi-story building illustration

#### brand-partner-icon.png
- Size: 120x120px (2x for retina)
- Design: **Orange megaphone/bullhorn**
- Style: Line art illustration
- Colors: **#FF9A76** (orange/coral)
- Background: Transparent
- Reference: Megaphone icon with sound waves

## How to Implement Once Assets Are Ready

### Step 1: Add Background Image

Uncomment line 51 in `Login.razor`:

```razor
RoleSelectionBackgroundImage="@iThemeService.backgroundImage("images/pictures/Konnect_getstarted_7.png")"
```

### Step 2: Replace Font Awesome Icons

Update `LoadRoleOptions()` in `Login.razor.cs`:

```csharp
private List<RoleOption> LoadRoleOptions()
{
    var roleOptions = new List<RoleOption>
    {
        new RoleOption
        {
            Role = PartnerRole.FieldPartner,
            Title = "Field Partner",
            Description = "Work on the ground and connect with local places",
            IconPath = iThemeService.url("images/icons/field-partner-icon.png"),
            IsEnabled = true
        },
        new RoleOption
        {
            Role = PartnerRole.ApartmentPartner,
            Title = "Apartment Partner",
            Description = "List your apartment or society to host promotions",
            IconPath = iThemeService.url("images/icons/apartment-partner-icon.png"),
            IsEnabled = true
        },
        new RoleOption
        {
            Role = PartnerRole.BrandPartner,
            Title = "Brand Partner",
            Description = "Create campaigns and promote your brand locally",
            IconPath = iThemeService.url("images/icons/brand-partner-icon.png"),
            IsEnabled = true
        }
    };

    return roleOptions;
}
```

## Design Tools & Resources

### Recommended Tools
- **Background Image**: Unsplash, Pexels (search: "people sunset street", "community gathering")
- **Icons**: Figma, Adobe Illustrator, or Canva
- **Icon Libraries**: Heroicons, Feather Icons, Material Icons (for inspiration)

### Color Palette Reference
- Primary: `#ff9a76` (Coral)
- Secondary: `#f87062` (Red-Orange)
- Light: `#fad0c4` (Peach)
- Text: `#2d2d2d` (Dark Gray)

## Current Functionality

✅ Role selection works with temporary icons  
✅ Gradient background displays correctly  
✅ Cards have proper frosted glass effect  
✅ Navigation flow is complete  

⏳ Waiting for final assets to match mockup

## Contact

If you need help with asset specifications or have questions, please refer to `RoleSelection_Assets.md` for detailed requirements.
