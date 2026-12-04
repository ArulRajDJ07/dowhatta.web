# Konnect GetStarted Carousel - Image Assets Guide

## Required Images

Based on the carousel mockup, you'll need to create/place the following images in your `wwwroot/images/pictures/` directory:

### Slide Images (1920x1080 recommended)

1. **Konnect_slide1.png**
   - Content: Outdoor community gathering with buildings
   - Title: "Welcome to KONNET"
   - Description: "Connecting Brands with Real People"

2. **Konnect_slide2.png**
   - Content: Park/outdoor event with people
   - Title: "Promote Your Brand Locally"
   - Description: "Reach people in apartments, schools & local communities"

3. **Konnect_slide3.png**
   - Content: School or apartment building exterior
   - Title: "List Your Space"
   - Description: "Apartments, schools & restaurants can host promotions"

4. **Konnect_slide4.png**
   - Content: Crowd at event/gathering
   - Title: "Simple & Powerful"
   - Description: "Brands create campaigns → Places host → People engage"

5. **Konnect_slide5.png**
   - Content: Concert/festival crowd at sunset
   - Title: "Start Connecting"
   - Description: "Grow your brand or earn from your space"

### Logo Image

- **Konnent_Logo.png** (280x60 recommended)
  - KONNET logo with red wing icon
  - Transparent background
  - High resolution for retina displays

## Image Specifications

- **Format**: PNG (for transparency) or JPG
- **Dimensions**: 1920x1080 (Full HD) for slides
- **Logo**: 280x60 (or scalable SVG)
- **File Size**: Optimize to < 500KB per image for fast loading
- **Color Space**: sRGB

## Folder Structure

```
wwwroot/
└── images/
    └── pictures/
        ├── Konnent_Logo.png
        ├── Konnect_slide1.png
        ├── Konnect_slide2.png
        ├── Konnect_slide3.png
        ├── Konnect_slide4.png
        └── Konnect_slide5.png
```

## Alternative Naming (if different)

If your images have different names, update the `LoadGetStartedSlidesFromAPI()` method in `Login.razor.cs`:

```csharp
BackgroundImage = iThemeService.backgroundImage("images/pictures/YOUR_IMAGE_NAME.png")
```

## Image Optimization Tips

1. **Compress images** using tools like TinyPNG or ImageOptim
2. **Use WebP format** for better compression (with PNG fallback)
3. **Implement lazy loading** for images not immediately visible
4. **Consider CDN** for faster delivery

## Responsive Images

For better mobile performance, consider creating multiple sizes:

```
Konnect_slide1.png       (1920x1080 - Desktop)
Konnect_slide1_md.png    (1280x720 - Tablet)
Konnect_slide1_sm.png    (640x360 - Mobile)
```

Then update the carousel to use responsive images based on screen size.
