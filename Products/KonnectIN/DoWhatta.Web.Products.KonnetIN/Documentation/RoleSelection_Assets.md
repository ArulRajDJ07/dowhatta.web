# Required Assets for Role Selection Feature

## Icon Assets Needed

Please create and place the following icon files in:
`Products\KonnectIN\DoWhatta.Web.Products.KonnetIN\wwwroot\images\icons\`

### 1. field-partner-icon.png
- **Purpose**: Field Partner role icon
- **Recommended Size**: 60x60px (or larger for retina displays)
- **Design**: Person with megaphone or person with briefcase
- **Color**: Can be any color (will be inverted to white in Konnect theme)
- **Format**: PNG with transparent background

### 2. apartment-partner-icon.png
- **Purpose**: Apartment Partner role icon
- **Recommended Size**: 60x60px (or larger for retina displays)
- **Design**: Building/apartment icon with promotional elements
- **Color**: Can be any color (will be inverted to white in Konnect theme)
- **Format**: PNG with transparent background

### 3. brand-partner-icon.png
- **Purpose**: Brand Partner role icon
- **Recommended Size**: 60x60px (or larger for retina displays)
- **Design**: Megaphone or marketing/branding icon
- **Color**: Can be any color (will be inverted to white in Konnect theme)
- **Format**: PNG with transparent background

## Background Image

Please create and place the following background image in:
`Products\KonnectIN\DoWhatta.Web.Products.KonnetIN\wwwroot\images\pictures\`

### Konnect_role_background.png
- **Purpose**: Background image for role selection page
- **Recommended Size**: 1080x1920px (portrait) or 1920x1080px (landscape)
- **Design**: Warm outdoor scene with people (similar to mockup)
- **Color Palette**: Peach, coral, warm tones matching Konnect brand
- **Elements**: Should complement the frosted glass cards
- **Format**: PNG or JPG
- **File Size**: Optimize for web (< 500KB)

## Alternative: Use Existing Icons (Temporary Solution)

If you don't have custom icons yet, you can use placeholder icons or Font Awesome classes:

Update the `LoadRoleOptions()` method in `Login.razor.cs`:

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
            IconClass = "fa fa-user-tie fa-3x",  // Using Font Awesome instead
            IsEnabled = true
        },
        new RoleOption
        {
            Role = PartnerRole.ApartmentPartner,
            Title = "Apartment Partner",
            Description = "List your apartment or society to host promotions",
            IconClass = "fa fa-building fa-3x",  // Using Font Awesome instead
            IsEnabled = true
        },
        new RoleOption
        {
            Role = PartnerRole.BrandPartner,
            Title = "Brand Partner",
            Description = "Create campaigns and promote your brand locally",
            IconClass = "fa fa-bullhorn fa-3x",  // Using Font Awesome instead
            IsEnabled = true
        }
    };

    return roleOptions;
}
```

And update `HiggsRoleSelection.razor` icon section:

```razor
@if (!string.IsNullOrWhiteSpace(role.IconPath))
{
    <div class="role-icon">
        <img src="@role.IconPath" alt="@role.Title" class="@role.IconClass" />
    </div>
}
else if (!string.IsNullOrWhiteSpace(role.IconClass))
{
    <div class="role-icon">
        <i class="@role.IconClass"></i>
    </div>
}
```

## Image Sources

You can find suitable images from:
- **Unsplash**: https://unsplash.com/ (Free high-quality images)
- **Pexels**: https://pexels.com/ (Free stock photos)
- **Flaticon**: https://flaticon.com/ (Icon sets)
- **Font Awesome**: https://fontawesome.com/ (Icon fonts)

## Design Guidelines

### Colors (Konnect Brand)
- Primary: #ff9a76 (Coral/Peach)
- Secondary: #fad0c4 (Light Peach)
- Accent: #f87062 (Darker Coral)
- Text: #2d2d2d (Dark Gray)
- Card Background: rgba(255, 255, 255, 0.75)

### Icon Style
- Flat design preferred
- Simple, recognizable shapes
- Consistent stroke width
- Transparent background
- High contrast

### Background Image Style
- Warm lighting
- Outdoor scene
- People interacting
- Slightly blurred for text overlay
- Not too busy/cluttered

---

**Status**: ⚠️ Assets Required  
**Priority**: Medium (Can use Font Awesome icons temporarily)
