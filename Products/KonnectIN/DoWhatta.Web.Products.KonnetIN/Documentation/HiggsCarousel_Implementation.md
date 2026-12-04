# HiggsIdentityForm Carousel Extension - Implementation Documentation

## Overview
This implementation extends the `HiggsIdentityForm` component to support a carousel feature for the GetStarted section, allowing metadata-driven onboarding slides.

## Architecture

### 1. Components Created/Modified

#### New Components:
1. **GetStartedSlide.cs** - Model class for carousel slides
   - Location: `Higgs.Blazor.Library\Higgs.Blazor\Models\GetStartedSlide.cs`
   - Properties:
     - `Order`: Slide sequence
     - `Title`: Slide title (supports HTML markup)
     - `Description`: Slide description text
     - `BackgroundImage`: Background image URL
     - `ButtonText`: Button text (Next/Get Started)
     - `IsActive`: Active state indicator

2. **HiggsCarousel.razor** - Carousel component
   - Location: `Higgs.Blazor.Library\Higgs.Blazor\Components\Platform\Mobile\Identity\HiggsCarousel.razor`
   - Features:
     - Auto-renders slides from collection
     - Static logo support
     - Dynamic title and description
     - Background image transitions
     - Pagination dots with click navigation
     - Automatic slide ordering

#### Modified Components:
1. **HiggsIdentityForm.razor**
   - Added support for `GetStartedSlides` parameter
   - Conditional rendering: Shows carousel if slides provided, otherwise shows standard banner
   - Backward compatible with existing implementations

2. **Login.razor.cs** (KonnectIN)
   - Added `GetStartedSlides` property
   - Added `LoadGetStartedSlidesFromAPI()` method (ready for API integration)
   - Loads slides during initialization

3. **Login.razor** (KonnectIN)
   - Removed hard-coded `PaginationDotsHtml`
   - Added `GetStartedSlides` binding

## Usage

### Basic Implementation (Current - KonnectIN)

```razor
<HiggsIdentityForm 
    FormView="@AppView.Login"
    AppState="@AppState"
    LogoUrl="@iThemeService.url("images/pictures/Konnent_Logo.png")"
    ShowLogo="true"
    LogoHeight="60"
    LogoWidth="280"
    AuthType="@IdentityAuthMethod.Basic"
    OnFormActionEvents="@OnActionHandler"
    Stage="@IdentityStage.GetStarted"
    CustomContainerClass="konnect-getstarted"
    CustomButtonClass="btn-getstarted"
    CustomLogoClass="konnect-logo"
    GetStartedSlides="@GetStartedSlides" />
```

### Code-Behind (Login.razor.cs)

```csharp
protected List<GetStartedSlide> GetStartedSlides { get; set; }

protected async override Task OnInitializedAsync()
{
    // Load slides from API or create default
    GetStartedSlides = await LoadGetStartedSlidesFromAPI();
    
    IsGetStarted = true;
    await base.OnInitializedAsync();
}
```

## API Integration (Future)

### Expected API Response Format

```json
{
  "slides": [
    {
      "order": 1,
      "title": "Welcome to<br/><span class='brand-name'>KONNET</span>",
      "description": "Connecting Brands with Real People",
      "backgroundImage": "/images/pictures/slide1.png",
      "buttonText": "Next"
    },
    {
      "order": 2,
      "title": "Promote Your Brand Locally",
      "description": "Reach people in apartments, schools & local communities",
      "backgroundImage": "/images/pictures/slide2.png",
      "buttonText": "Next"
    }
    // ... more slides
  ]
}
```

### API Integration Steps

1. **Update LoadGetStartedSlidesFromAPI() method:**

```csharp
private async Task<List<GetStartedSlide>> LoadGetStartedSlidesFromAPI()
{
    try
    {
        var response = await HttpServiceClient.Get<GetStartedSlidesResponse>(
            $"{ServiceSettings.BaseUrl}/api/onboarding/getstarted-slides"
        );
        
        if (response?.Slides != null && response.Slides.Any())
        {
            // Transform API response to match theme service URLs
            foreach (var slide in response.Slides)
            {
                slide.BackgroundImage = iThemeService.backgroundImage(slide.BackgroundImage);
            }
            return response.Slides;
        }
    }
    catch (Exception ex)
    {
        // Log error
        Console.WriteLine($"Error loading slides: {ex.Message}");
    }
    
    // Fallback to default slides
    return GetDefaultSlides();
}
```

2. **Create API DTO:**

```csharp
public class GetStartedSlidesResponse
{
    public List<GetStartedSlide> Slides { get; set; }
}
```

## Features

### 1. Static Logo
- Logo remains constant across all slides
- Configurable height and width
- Custom CSS class support

### 2. Dynamic Content
- Title and description change per slide
- Supports HTML markup in title (e.g., `<br/>`, `<span>`)
- Background images transition smoothly

### 3. Navigation
- **Next Button**: Advances to next slide
- **Get Started Button**: Shows on last slide, triggers onboarding completion
- **Pagination Dots**: 
  - Visual indicator of current slide
  - Clickable to jump to specific slide
  - Auto-generated based on slide count

### 4. Carousel Behavior
- Smooth fade transitions between slides
- Auto-ordering by `Order` property
- No animation on first load
- CSS-based transitions for performance

## Styling

### Custom Classes
- `konnect-getstarted`: Container customization
- `btn-getstarted`: Button styling
- `konnect-logo`: Logo styling
- `brand-name`: Brand name highlight in title

### CSS Variables (Customizable)
Located in: `HiggsCarousel.razor.css`

```css
.carousel-slide {
    transition: opacity 0.5s ease-in-out; /* Slide transition speed */
}

.konnect-pagination .dot {
    width: 10px;  /* Dot size */
    height: 10px;
    gap: 10px;    /* Spacing between dots */
}
```

## Backward Compatibility

The implementation is fully backward compatible:

1. **Without GetStartedSlides**: Falls back to standard `HiggsBanner` behavior
2. **Existing Projects**: No changes required unless carousel feature is desired
3. **Optional Parameter**: `GetStartedSlides` is nullable, making it completely optional

## Testing Checklist

- [ ] Carousel loads with multiple slides
- [ ] Logo remains static across slides
- [ ] Title and description update per slide
- [ ] Background images change correctly
- [ ] "Next" button advances slides
- [ ] "Get Started" button shows on last slide and triggers action
- [ ] Pagination dots reflect current slide
- [ ] Clicking pagination dots navigates to correct slide
- [ ] API integration works when backend is ready
- [ ] Fallback to default slides on API error
- [ ] Responsive design on mobile devices
- [ ] Smooth transitions between slides

## Migration Guide for Other Products

To enable carousel in other products (Studio, Bewell, etc.):

1. **Add GetStartedSlides property** to Login.razor.cs
2. **Create LoadGetStartedSlidesFromAPI()** method with product-specific slides
3. **Update Login.razor** to pass `GetStartedSlides` parameter
4. **Customize CSS** classes for product branding

Example for Studio:
```csharp
private async Task<List<GetStartedSlide>> LoadGetStartedSlidesFromAPI()
{
    return new List<GetStartedSlide>
    {
        new GetStartedSlide
        {
            Order = 1,
            Title = "Welcome to Studio",
            Description = "Your creative workspace",
            BackgroundImage = iThemeService.backgroundImage("images/studio/slide1.png"),
            ButtonText = "Next"
        }
        // Add more slides
    };
}
```

## Performance Considerations

1. **Image Loading**: Preload images for smooth transitions
2. **CSS Transitions**: Uses GPU-accelerated CSS for animations
3. **Lazy Loading**: Slides are rendered but hidden (display: none)
4. **API Caching**: Consider caching API response for subsequent visits

## Future Enhancements

1. **Auto-advance**: Timer-based automatic slide progression
2. **Swipe Gestures**: Touch/swipe navigation on mobile
3. **Animation Options**: Different transition effects (slide, fade, zoom)
4. **Progress Bar**: Visual progress indicator
5. **Skip Button**: Allow users to skip onboarding
6. **Video Support**: Embed video in slides
7. **Analytics**: Track which slides users view/skip

## Support & Maintenance

For issues or questions:
- Check build logs for compilation errors
- Verify API endpoint is returning correct format
- Ensure image paths are valid
- Review CSS customizations for conflicts

---

**Version**: 1.0  
**Date**: 2024  
**Author**: DoWhatta Development Team
