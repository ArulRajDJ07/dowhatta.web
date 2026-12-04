# Konnect GetStarted Carousel - Quick Start

## What Was Implemented

The `HiggsIdentityForm` component has been extended to support a carousel feature for the GetStarted/onboarding section. This implementation is:
- ✅ **Metadata-driven**: Ready for API integration
- ✅ **Reusable**: Can be used across all DoWhatta products
- ✅ **Backward compatible**: Doesn't break existing implementations
- ✅ **Mobile-optimized**: Responsive design with smooth transitions

## Files Created/Modified

### New Files
1. `Higgs.Blazor.Library\Higgs.Blazor\Models\GetStartedSlide.cs` - Slide model
2. `Higgs.Blazor.Library\Higgs.Blazor\Components\Platform\Mobile\Identity\HiggsCarousel.razor` - Carousel component
3. `Higgs.Blazor.Library\Higgs.Blazor\Components\Platform\Mobile\Identity\HiggsCarousel.razor.css` - Carousel styles
4. Documentation files in `Products\KonnectIN\DoWhatta.Web.Products.KonnetIN\Documentation\`

### Modified Files
1. `Higgs.Blazor.Library\Higgs.Blazor\Components\Platform\Mobile\Identity\HiggsIdentityForm.razor` - Added carousel support
2. `Products\KonnectIN\DoWhatta.Web.Products.KonnetIN\Pages\Features\User\Login.razor.cs` - Added carousel data loading
3. `Products\KonnectIN\DoWhatta.Web.Products.KonnetIN\Pages\Features\User\Login.razor` - Removed hardcoded pagination, added GetStartedSlides parameter

## How It Works

### Current Implementation (Static Data)
```csharp
// In Login.razor.cs
protected List<GetStartedSlide> GetStartedSlides { get; set; }

protected async override Task OnInitializedAsync()
{
    // Loads 5 predefined slides
    GetStartedSlides = await LoadGetStartedSlidesFromAPI();
}
```

### Features
1. **Static Logo**: KONNET logo stays visible across all slides
2. **Dynamic Content**: Title, description, and background image change per slide
3. **Smart Buttons**: Shows "Next" for slides 1-4, "Get Started" on slide 5
4. **Interactive Dots**: Click pagination dots to jump to any slide
5. **Smooth Transitions**: CSS-powered fade animations

## Next Steps

### 1. Add Images
Place these images in `wwwroot/images/pictures/`:
- `Konnent_Logo.png` (280x60)
- `Konnect_slide1.png` through `Konnect_slide5.png` (1920x1080)

See `Carousel_ImageAssets_Guide.md` for details.

### 2. Test the Carousel
1. Build and run the KonnectIN project
2. Navigate to the login page (`/`)
3. You should see the carousel with 5 slides
4. Test:
   - Click "Next" to advance slides
   - Click pagination dots to jump to slides
   - Verify "Get Started" appears on slide 5

### 3. API Integration (When Ready)
Update `LoadGetStartedSlidesFromAPI()` in `Login.razor.cs`:

```csharp
private async Task<List<GetStartedSlide>> LoadGetStartedSlidesFromAPI()
{
    try
    {
        var response = await HttpServiceClient.Get<GetStartedSlidesResponse>(
            $"{ServiceSettings.BaseUrl}/api/onboarding/getstarted-slides?productId=konnectin"
        );
        
        if (response?.Slides != null && response.Slides.Any())
        {
            foreach (var slide in response.Slides)
            {
                slide.BackgroundImage = iThemeService.backgroundImage(slide.BackgroundImage);
            }
            return response.Slides;
        }
    }
    catch (Exception ex)
    {
        // Log error and fallback to default
    }
    
    return GetDefaultSlides(); // Current implementation
}
```

See `Sample_API_Controller.cs` for backend reference.

## Customization

### Change Slide Count
Simply add/remove slides in `LoadGetStartedSlidesFromAPI()` method.

### Modify Styles
Edit `HiggsCarousel.razor.css`:
- Transition speed
- Pagination dot size/color
- Brand colors

### Different Products
To use in Studio/Bewell/etc:
1. Copy the pattern from `Login.razor.cs`
2. Create product-specific slides
3. Use different images and text

## Troubleshooting

### Build Errors
✅ **Solution already built successfully**

### Images Not Showing
- Verify image paths in `wwwroot/images/pictures/`
- Check browser console for 404 errors
- Ensure `iThemeService.backgroundImage()` is working

### Carousel Not Appearing
- Check that `GetStartedSlides` is not null
- Verify `IsGetStarted` is true
- Look for JavaScript console errors

## Documentation Files

1. **HiggsCarousel_Implementation.md** - Comprehensive technical documentation
2. **Carousel_ImageAssets_Guide.md** - Image specifications and naming
3. **Sample_API_Controller.cs** - Backend API reference template

## Support

For questions or issues:
1. Check the documentation files
2. Review build logs
3. Verify all file paths
4. Test in different browsers

---

**Status**: ✅ Ready for Testing  
**Build**: ✅ Successful  
**Next**: Add images and test the carousel
