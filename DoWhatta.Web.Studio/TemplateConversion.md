# Higgs Blazor Template Conversion Master Prompt

## Purpose
This document serves as the master guide for converting purchased HTML theme templates into Higgs Blazor components for the DoWhatta.Web platform.

---

## 🎯 Conversion Strategy

### Prerequisites
- HTML theme files are located in `wwwroot/higgs.theme/`
- CSS and JavaScript assets are already referenced and mapped
- Theme structure: `portal/`, `mobile/`, `studio/` folders
- All asset paths use `ThemeService` for dynamic resolution

### Token-Efficient Workflow
1. **Place HTML files** in: `wwwroot/higgs.theme/_templates/[platform]/`
2. **Reference file path** instead of pasting content
3. **Convert incrementally** - one component at a time
4. **Test and iterate** after each conversion

---

## 📋 Conversion Process

### Step 1: Analyze HTML Structure
When given an HTML file path, analyze:
- Main container structure
- Data-binding opportunities (static text → parameters)
- Event handlers (onclick → @onclick)
- Conditional rendering (display:none → @if)
- Loop structures (repeated elements → @foreach)
- Form inputs and validation

### Step 2: Create Higgs Component

#### Component Location Pattern
```
Higgs.Blazor/Components/Platform/[Type]/[ComponentName].razor
```

**Platform Types:**
- `Mobile/` - Mobile-specific components
- `Portal/` - Desktop/web portal components
- `Studio/` - Admin/studio components
- `Basic/` - Platform-agnostic base components

**Component Types:**
- `Identity/` - Login, registration, authentication
- `Commerce/` - Products, cart, checkout
- `Social/` - Posts, comments, feeds
- `Navigation/` - Menus, headers, footers
- `Forms/` - Input controls, validation
- `Cards/` - Data display cards
- `Layouts/` - Page layouts, containers

#### Component Structure Template
```razor
@namespace Higgs.Blazor.Components.Platform.[Type]
@inherits HiggsComponentBase

<!-- HTML markup with CSS classes preserved -->
<div class="@CssClass [original-theme-classes]">
    @ChildContent
</div>

@code {
    [Parameter] public string? CssClass { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
    
    // Add component-specific parameters
}
```

### Step 3: Parameter Extraction Rules

#### Convert Static Content to Parameters
```html
<!-- HTML: -->
<h1>Welcome Back</h1>

<!-- Blazor: -->
<h1>@Title</h1>

@code {
    [Parameter] public string Title { get; set; } = "Welcome Back";
}
```

#### Convert Inline Styles to Parameters
```html
<!-- HTML: -->
<div style="background-image: url('images/bg.jpg')">

<!-- Blazor: -->
<div style="background-image: url('@iThemeService.backgroundImage(BackgroundImage)')">

@code {
    [Parameter] public string BackgroundImage { get; set; } = "images/bg.jpg";
    [Inject] private ThemeService iThemeService { get; set; } = default!;
}
```

#### Convert Events
```html
<!-- HTML: -->
<button onclick="handleClick()">Submit</button>

<!-- Blazor: -->
<button @onclick="OnClick">@ButtonText</button>

@code {
    [Parameter] public string ButtonText { get; set; } = "Submit";
    [Parameter] public EventCallback OnClick { get; set; }
}
```

### Step 4: Preserve CSS Classes
**CRITICAL:** Keep all original theme CSS classes intact!

```html
<!-- Original HTML: -->
<div class="card product-card shadow-lg rounded-3">

<!-- Blazor: Preserve all classes -->
<div class="card product-card shadow-lg rounded-3 @CssClass">
```

---

## 🏗️ Component Patterns

### Pattern 1: Simple Display Component
```razor
@namespace Higgs.Blazor.Components.Platform.Cards

<div class="card @CssClass">
    <div class="card-header">@Title</div>
    <div class="card-body">
        @ChildContent
    </div>
</div>

@code {
    [Parameter] public string? Title { get; set; }
    [Parameter] public string? CssClass { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
```

### Pattern 2: Data-Driven Component
```razor
@namespace Higgs.Blazor.Components.Platform.Commerce
@typeparam TItem

<div class="product-grid @CssClass">
    @foreach (var item in Items)
    {
        <div class="product-item">
            @ItemTemplate(item)
        </div>
    }
</div>

@code {
    [Parameter] public IEnumerable<TItem> Items { get; set; } = [];
    [Parameter] public RenderFragment<TItem>? ItemTemplate { get; set; }
    [Parameter] public string? CssClass { get; set; }
}
```

### Pattern 3: Form Component
```razor
@namespace Higgs.Blazor.Components.Platform.Forms
@inherits HiggsComponentBase

<EditForm Model="@Model" OnValidSubmit="@HandleSubmit" class="@CssClass">
    <DataAnnotationsValidator />
    <ValidationSummary />
    
    @ChildContent
    
    <button type="submit" class="btn btn-primary">@SubmitText</button>
</EditForm>

@code {
    [Parameter] public object? Model { get; set; }
    [Parameter] public EventCallback OnValidSubmit { get; set; }
    [Parameter] public string SubmitText { get; set; } = "Submit";
    [Parameter] public string? CssClass { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
    
    private async Task HandleSubmit()
    {
        await OnValidSubmit.InvokeAsync();
    }
}
```

### Pattern 4: Identity Component (Following Existing Pattern)
```razor
@namespace Higgs.Blazor.Components.Platform.Identity
@inherits HiggsComponentBase

<div class="identity-container @CssClass">
    <div class="identity-background" 
         style="background-image: url('@iThemeService.backgroundImage(Image)')">
    </div>
    
    <div class="identity-content">
        <h2>@FormName</h2>
        <p>@FormDescription</p>
        
        @if (Stage == IdentityStage.Login)
        {
            <!-- Login form fields -->
        }
        else if (Stage == IdentityStage.Password)
        {
            <!-- Password form fields -->
        }
    </div>
</div>

@code {
    [Parameter] public string FormName { get; set; } = string.Empty;
    [Parameter] public string FormDescription { get; set; } = string.Empty;
    [Parameter] public string Image { get; set; } = string.Empty;
    [Parameter] public IdentityStage Stage { get; set; }
    [Parameter] public EventCallback<FormActionEventArgs> OnFormActionEvents { get; set; }
    [Parameter] public string? CssClass { get; set; }
    
    [Inject] private ThemeService iThemeService { get; set; } = default!;
}
```

---

## 🎨 Asset Reference Patterns

### Images
```razor
<!-- Static -->
<img src="@iThemeService.backgroundImage("images/logo.png")" />

<!-- Dynamic Parameter -->
<img src="@iThemeService.backgroundImage(ImagePath)" />

@code {
    [Parameter] public string ImagePath { get; set; } = "images/default.png";
}
```

### Icons (Font Icons)
```razor
<!-- Keep original icon classes -->
<i class="bi bi-person"></i>
<i class="fas fa-shopping-cart"></i>
```

### Background Images
```razor
<div style="background-image: url('@iThemeService.backgroundImage(BackgroundImage)')">
```

---

## 🔧 Naming Conventions

### Component Names
- **Prefix:** `Higgs` (e.g., `HiggsProductCard`, `HiggsLoginForm`)
- **Suffix by Type:**
  - `Card` - Display cards
  - `Form` - Input forms
  - `List` - List components
  - `Grid` - Grid layouts
  - `Modal` - Modals/dialogs
  - `Nav` - Navigation components
  - `Header/Footer` - Page sections
  - `Carousel` - Sliders/carousels

### Parameter Names
- **PascalCase** for all parameters
- **Descriptive names:** `Title`, `Description`, `ImagePath`, `OnClick`
- **Boolean prefix:** `IsVisible`, `IsEnabled`, `HasBorder`
- **Event prefix:** `On[EventName]` (e.g., `OnItemClick`, `OnFormSubmit`)

---

## 📝 Code Style Requirements

### Required Attributes
```csharp
[Parameter] public string? Title { get; set; }          // Nullable for optional
[Parameter] public string Name { get; set; } = "";      // Required with default
[Parameter] public bool IsVisible { get; set; } = true; // Boolean with default
[Parameter] public EventCallback OnClick { get; set; }  // Events
[Parameter] public RenderFragment? ChildContent { get; set; } // Content projection
```

### Injected Services Pattern
```csharp
[Inject] private ThemeService iThemeService { get; set; } = default!;
[Inject] private IDoWhattaContextService AppContextService { get; set; } = default!;
```

### Inheritance Pattern
```csharp
@inherits HiggsComponentBase
// OR
@inherits HiggsPageActionBase<TResponse>
```

---

## ✅ Conversion Checklist

For each HTML → Blazor conversion, verify:

- [ ] Original CSS classes preserved
- [ ] Static text converted to parameters with defaults
- [ ] Images use `ThemeService.backgroundImage()`
- [ ] Events converted to `EventCallback`
- [ ] Conditional rendering uses `@if` not display:none
- [ ] Lists use `@foreach` not repeated HTML
- [ ] Component follows Higgs naming convention
- [ ] Namespace matches folder structure
- [ ] Parameters have XML documentation (if complex)
- [ ] Component compiles without errors
- [ ] Component tested in isolation

---

## 🚀 Conversion Request Format

To convert an HTML template, provide:

```
Convert: wwwroot/higgs.theme/_templates/[platform]/[filename].html
Component Name: Higgs[Name]
Location: Higgs.Blazor/Components/Platform/[Type]/
Platform: [Mobile/Portal/Studio]
Key Parameters: [List expected parameters]
```

**Example:**
```
Convert: wwwroot/higgs.theme/_templates/mobile/product-card.html
Component Name: HiggsProductCard
Location: Higgs.Blazor/Components/Platform/Mobile/Commerce/
Platform: Mobile
Key Parameters: ProductName, Price, ImageUrl, OnAddToCart
```

---

## 📚 Reference Components

### Existing Higgs Components to Reference
- `HiggsIdentityForm` - Identity/authentication forms
- `HiggsPageHeader` - Page headers
- `HiggsOnboardingCarousel` - Onboarding carousels
- `HiggsLoginPageBase` - Login base class

### ThemeService Methods
```csharp
iThemeService.backgroundImage(string path)  // Resolves theme image paths
```

---

## 🔍 Common Conversions

| HTML | Blazor |
|------|--------|
| `<div id="content">` | `<div id="@Id">` |
| `onclick="func()"` | `@onclick="HandleClick"` |
| `<input value="text">` | `<input @bind="Value">` |
| `<span>Text</span>` | `<span>@Text</span>` |
| `style="display: none"` | `@if (IsVisible)` |
| Repeated `<div>` | `@foreach (var item in Items)` |

---

## 🎯 Success Criteria

A successful conversion should:
1. ✅ Render identically to the original HTML
2. ✅ Use all original CSS classes
3. ✅ Be reusable with parameters
4. ✅ Follow Higgs component patterns
5. ✅ Compile without errors
6. ✅ Work in Blazor WebAssembly context
7. ✅ Support .NET 10 / C# 14

---

## 📄 License & Theme Attribution

- HTML theme purchased and licensed for DoWhatta.Web
- CSS/JS assets embedded in `wwwroot/higgs.theme/`
- Blazor components are custom implementations using the theme's styling
- Maintain original class names for theme compatibility

---

**Last Updated:** 2025
**Platform:** .NET 10, C# 14, Blazor WebAssembly
**Component Library:** Higgs.Blazor
