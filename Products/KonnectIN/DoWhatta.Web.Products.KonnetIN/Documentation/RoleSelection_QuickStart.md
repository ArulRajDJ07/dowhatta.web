## 🚀 Quick Start: Role Selection Feature

### What You Have Now

After the 6th GetStarted slide, users will see a "Choose Your Role" page with three options:
1. **Field Partner** - Work on the ground and connect with local places
2. **Apartment Partner** - List your apartment or society to host promotions
3. **Brand Partner** - Create campaigns and promote your brand locally

### To Run & Test

1. **Build the project** (already successful ✅)
   ```powershell
   dotnet build
   ```

2. **Run the application**
   ```powershell
   dotnet run --project Products\KonnectIN\DoWhatta.Web.Products.KonnetIN
   ```

3. **Navigate through the flow**
   - Open browser to application URL
   - View GetStarted slides (6 total)
   - Click through all slides
   - On 6th slide, click "Login / Register"
   - **Role selection page should appear** ✨

### Expected Behavior

✅ **GetStarted Stage**: 6 carousel slides with Konnect branding
✅ **Role Selection Stage**: Choose Your Role page with 3 partner cards
✅ **Login Stage**: Standard login after role selection

### If Icons Don't Show

The role icons might not display if the image files don't exist yet. You have two options:

#### Option 1: Add Icon Images (Recommended)
Place these files in `wwwroot/images/icons/`:
- field-partner-icon.png
- apartment-partner-icon.png
- brand-partner-icon.png

#### Option 2: Use Font Awesome Icons (Quick Fix)
Update `Login.razor.cs` → `LoadRoleOptions()`:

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
            IconClass = "fa fa-user-tie fa-3x", // ← Use this instead of IconPath
            IsEnabled = true
        },
        new RoleOption
        {
            Role = PartnerRole.ApartmentPartner,
            Title = "Apartment Partner",
            Description = "List your apartment or society to host promotions",
            IconClass = "fa fa-building fa-3x", // ← Use this instead of IconPath
            IsEnabled = true
        },
        new RoleOption
        {
            Role = PartnerRole.BrandPartner,
            Title = "Brand Partner",
            Description = "Create campaigns and promote your brand locally",
            IconClass = "fa fa-bullhorn fa-3x", // ← Use this instead of IconPath
            IsEnabled = true
        }
    };
    return roleOptions;
}
```

Then update `HiggsRoleSelection.razor` (line ~50):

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
        <i class="@role.IconClass" style="color: white;"></i>
    </div>
}
```

### Accessing Selected Role

In any component after login, you can access the selected role:

```csharp
var role = AppState.UserProfile.SelectedRole;

switch (role)
{
    case PartnerRole.FieldPartner:
        // Show field partner features
        break;
    case PartnerRole.ApartmentPartner:
        // Show apartment partner features
        break;
    case PartnerRole.BrandPartner:
        // Show brand partner features
        break;
}
```

### Troubleshooting

❌ **Role selection page doesn't appear**
→ Check that `IsRoleSelection` is true in debugger after clicking "Get Started"
→ Verify `OnActionHandler` sets `IsRoleSelection = true` when stage is `GetStarted`

❌ **Icons don't show**
→ Use Font Awesome icons (see Option 2 above)
→ Or add image files to wwwroot/images/icons/

❌ **Theme doesn't look right**
→ Check `ProductType="Product.Konnect"` in Login.razor
→ Verify CSS file is loaded (inspect browser dev tools)

❌ **Build fails**
→ Clean and rebuild: `dotnet clean && dotnet build`
→ Check error messages for missing references

### Customization

**Change role titles/descriptions**: Edit `LoadRoleOptions()` in `Login.razor.cs`

**Change colors**: Edit `HiggsRoleSelection.razor.css` (search for `.konnect-theme`)

**Add more roles**: Add to `PartnerRole` enum and `LoadRoleOptions()` method

**Different roles per product**: Check `ProductType` in `LoadRoleOptions()` and return different options

### File Locations

📄 **Component**: `Higgs.Blazor.Library\Higgs.Blazor\Components\Platform\Mobile\Identity\HiggsRoleSelection.razor`
📄 **Styles**: `Higgs.Blazor.Library\Higgs.Blazor\Components\Platform\Mobile\Identity\HiggsRoleSelection.razor.css`
📄 **Model**: `Higgs.Blazor.Library\Higgs.Blazor\Models\RoleOption.cs`
📄 **Enums**: `Higgs.Blazor.Library\Higgs.Blazor\Common\GlobalEnum.cs`
📄 **Integration**: `Products\KonnectIN\DoWhatta.Web.Products.KonnetIN\Pages\Features\User\Login.razor.cs`

---

**Need Help?** Check the detailed documentation in:
- `RoleSelection_Implementation.md`
- `RoleSelection_Assets.md`
- `RoleSelection_Summary.md`
