# Carousel Data Flow - Complete Guide

## Overview
The carousel slide data flows from **Login.razor.cs** → **HiggsIdentityForm** → **HiggsCarousel**

## Data Flow Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                      Login.razor.cs                              │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │  LoadGetStartedSlidesFromAPI()                             │ │
│  │  - Creates List<GetStartedSlide>                           │ │
│  │  - Resolves image paths using iThemeService                │ │
│  │  - Returns slides with full CSS background-image paths    │ │
│  └─────────────────────────┬──────────────────────────────────┘ │
│                            │                                     │
│  ┌─────────────────────────▼──────────────────────────────────┐ │
│  │  protected List<GetStartedSlide> GetStartedSlides          │ │
│  └─────────────────────────┬──────────────────────────────────┘ │
└────────────────────────────┼────────────────────────────────────┘
                             │
                             │ Passed via parameter
                             │
┌────────────────────────────▼────────────────────────────────────┐
│                      Login.razor                                 │
│  <HiggsIdentityForm GetStartedSlides="@GetStartedSlides" />     │
└────────────────────────────┬────────────────────────────────────┘
                             │
                             │ Parameter binding
                             │
┌────────────────────────────▼────────────────────────────────────┐
│                  HiggsIdentityForm.razor                         │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │  [Parameter] public List<GetStartedSlide> GetStartedSlides │ │
│  └─────────────────────────┬──────────────────────────────────┘ │
│                            │                                     │
│  ┌─────────────────────────▼──────────────────────────────────┐ │
│  │  <HiggsCarousel Slides="@GetStartedSlides" />              │ │
│  └─────────────────────────┬──────────────────────────────────┘ │
└────────────────────────────┼────────────────────────────────────┘
                             │
                             │ Parameter binding (renamed to Slides)
                             │
┌────────────────────────────▼────────────────────────────────────┐
│                    HiggsCarousel.razor                           │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │  [Parameter] public List<GetStartedSlide> Slides           │ │
│  └─────────────────────────┬──────────────────────────────────┘ │
│                            │                                     │
│  ┌─────────────────────────▼──────────────────────────────────┐ │
│  │  foreach (var slide in Slides)                             │ │
│  │  {                                                          │ │
│  │     <div class="caption-bg" style="@slide.BackgroundImage"/>│ │
│  │     <h1>@slide.Title</h1>                                   │ │
│  │     <p>@slide.Description</p>                               │ │
│  │     <button>@slide.ButtonText</button>                      │ │
│  │  }                                                          │ │
│  └────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

## Implementation Details

### 1. **Login.razor.cs** - Data Source
```csharp
protected List<GetStartedSlide> GetStartedSlides { get; set; }

private async Task<List<GetStartedSlide>> LoadGetStartedSlidesFromAPI()
{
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
        // ... more slides
    };
    
    return slides;
}

protected async override Task OnInitializedAsync()
{
    GetStartedSlides = await LoadGetStartedSlidesFromAPI(); // ← Loads data
}
```

**Key Points:**
- `iThemeService.backgroundImage()` converts image path to full CSS: `background-image:url(_content/Higgs.Blazor.Theme/appthemes/mobile/images/pictures/Konnect_getstarted_1.png)`
- Data is loaded in `OnInitializedAsync()`
- Property `GetStartedSlides` holds the data

### 2. **Login.razor** - Data Passthrough
```razor
<HiggsIdentityForm 
    GetStartedSlides="@GetStartedSlides"  ← Passes data to HiggsIdentityForm
    Stage="@IdentityStage.GetStarted"
    CustomContainerClass="konnect-getstarted"
    ... />
```

### 3. **HiggsIdentityForm.razor** - Conditional Rendering
```razor
@if (Stage == IdentityStage.GetStarted && GetStartedSlides != null && GetStartedSlides.Any())
{
    <HiggsCarousel 
        Slides="@GetStartedSlides"  ← Passes data to HiggsCarousel (parameter renamed)
        LogoUrl="@LogoUrl"
        CustomContainerClass="@CustomContainerClass"
        ... />
}

@code {
    [Parameter] public List<GetStartedSlide> GetStartedSlides { get; set; }  ← Receives data
}
```

**Key Points:**
- Only renders carousel when `Stage == IdentityStage.GetStarted` AND slides exist
- Falls back to standard `HiggsBanner` if no slides provided
- Renames parameter from `GetStartedSlides` to `Slides` when passing to carousel

### 4. **HiggsCarousel.razor** - Data Consumption
```razor
@foreach (var slide in Slides)
{
    <div class="carousel-slide @(CurrentSlideIndex == Slides.IndexOf(slide) ? "active" : "")">
        <div class="cover-header caption bottom-0">
            <h1>@((MarkupString)slide.Title)</h1>
            <p>@((MarkupString)slide.Description)</p>
            <button>@slide.ButtonText</button>
            <div class="caption-bg" style="@slide.BackgroundImage"></div>  ← Uses CSS
        </div>
    </div>
}

@code {
    [Parameter] public List<GetStartedSlide> Slides { get; set; }  ← Receives data
    
    protected override void OnInitialized()
    {
        if (Slides != null && Slides.Any())
        {
            Slides = Slides.OrderBy(s => s.Order).ToList();  ← Sorts by Order
        }
    }
}
```

**Key Points:**
- Receives data via `Slides` parameter
- Automatically sorts slides by `Order` property
- Uses `slide.BackgroundImage` directly in style attribute (already contains full CSS)
- Supports HTML markup in Title and Description via `MarkupString`

## Slide Model Structure

```csharp
public class GetStartedSlide
{
    public int Order { get; set; }              // Slide sequence (1, 2, 3, 4, 5)
    public string Title { get; set; }           // HTML supported: "Welcome to<br/><span>..."
    public string Description { get; set; }     // Plain text or HTML
    public string BackgroundImage { get; set; } // Full CSS: "background-image:url(...)"
    public string ButtonText { get; set; }      // "Next" or "Get Started"
    public bool IsActive { get; set; }          // Currently unused (future feature)
}
```

## Current Slide Configuration

**5 Slides defined:**

1. **Slide 1** - Welcome
   - Image: `Konnect_getstarted_1.png`
   - Button: "Next"

2. **Slide 2** - Promote Your Brand Locally
   - Image: `Konnect_getstarted_2.png`
   - Button: "Next"

3. **Slide 3** - List Your Space
   - Image: `Konnect_getstarted_3.png`
   - Button: "Next"

4. **Slide 4** - Simple & Powerful
   - Image: `Konnect_getstarted_4.png`
   - Button: "Next"

5. **Slide 5** - Start Connecting
   - Image: `Konnect_getstarted_5.png`
   - Button: "Get Started" (triggers login)

## Image Path Resolution

**Input:** `"images/pictures/Konnect_getstarted_1.png"`

**ThemeService Processing:**
```csharp
public string backgroundImage(string url)
{
    return $"background-image:url({ResolvePath(url)})";
}

private string ResolvePath(string url)
{
    // For KonnectIN (mobile theme):
    return $"_content/Higgs.Blazor.Theme/appthemes/mobile/{url}";
}
```

**Output:** `"background-image:url(_content/Higgs.Blazor.Theme/appthemes/mobile/images/pictures/Konnect_getstarted_1.png)"`

## Navigation Flow

1. **User opens app** → `Login.razor` renders
2. **OnInitializedAsync** → Calls `LoadGetStartedSlidesFromAPI()`
3. **LoadGetStartedSlidesFromAPI** → Creates 5 slides with resolved image paths
4. **GetStartedSlides** property set → Data available
5. **Login.razor** passes `GetStartedSlides` to `HiggsIdentityForm`
6. **HiggsIdentityForm** checks if `Stage == GetStarted` and slides exist
7. **HiggsCarousel** renders with slides
8. **User clicks "Next"** → `CurrentSlideIndex++` → Next slide shows
9. **User clicks "Get Started" (last slide)** → Triggers `OnGetStartedAction` → Navigates to login

## Debugging

### Console Output
```
Slide 1 Background Image CSS: background-image:url(_content/Higgs.Blazor.Theme/appthemes/mobile/images/pictures/Konnect_getstarted_1.png)
```

### Browser DevTools Inspection
```html
<div class="caption-bg" style="background-image:url(_content/Higgs.Blazor.Theme/appthemes/mobile/images/pictures/Konnect_getstarted_1.png)"></div>
```

### Verify Data Flow
1. Set breakpoint in `LoadGetStartedSlidesFromAPI()`
2. Check `GetStartedSlides` property after initialization
3. Inspect `Slides` parameter in `HiggsCarousel.OnInitialized()`
4. Verify `slide.BackgroundImage` contains full CSS string

## API Integration (Future)

When backend is ready:

```csharp
private async Task<List<GetStartedSlide>> LoadGetStartedSlidesFromAPI()
{
    try
    {
        // Call API
        var response = await HttpServiceClient.Get<GetStartedSlidesResponse>(
            $"{ServiceSettings.BaseUrl}/api/onboarding/getstarted-slides?productId=konnectin"
        );
        
        if (response?.Slides != null && response.Slides.Any())
        {
            // Transform API image paths using ThemeService
            foreach (var slide in response.Slides)
            {
                slide.BackgroundImage = iThemeService.backgroundImage(slide.BackgroundImage);
            }
            return response.Slides;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error loading slides: {ex.Message}");
    }
    
    // Fallback to default slides
    return GetDefaultSlides();
}
```

## Summary

✅ **Data Flow:** Login.razor.cs → HiggsIdentityForm → HiggsCarousel  
✅ **Parameter Names:** `GetStartedSlides` → `GetStartedSlides` → `Slides`  
✅ **Image Resolution:** ThemeService converts paths to full CSS  
✅ **Automatic Sorting:** Carousel sorts slides by `Order` property  
✅ **Backward Compatible:** Falls back to standard banner if no slides  

**Status:** ✅ Fully Implemented and Working
