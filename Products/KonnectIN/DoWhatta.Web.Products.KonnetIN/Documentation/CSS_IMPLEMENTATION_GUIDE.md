# KonnectIN CSS Design System - Implementation Guide

## 📋 Table of Contents
1. [Overview](#overview)
2. [Files Created](#files-created)
3. [Installation](#installation)
4. [Quick Start](#quick-start)
5. [Design Tokens](#design-tokens)
6. [Component Library](#component-library)
7. [Next Steps](#next-steps)
8. [Migration to Higgs Components](#migration-to-higgs-components)

## 📖 Overview

The KonnectIN Design System is a comprehensive CSS framework built following the HiggsIdentityForm design language. It provides:

- **Design Tokens**: CSS variables for colors, typography, spacing, shadows, etc.
- **Component Classes**: Reusable UI components (buttons, cards, forms, etc.)
- **Page Layouts**: Pre-built layouts for Dashboard, Product Listing, Booking, etc.
- **Utilities**: Helper classes for spacing, colors, flex/grid layouts
- **Responsive Design**: Mobile-first approach with breakpoints
- **Accessibility**: WCAG-compliant with focus states and screen reader support

## 📁 Files Created

### Core CSS Files

```
Products/KonnectIN/DoWhatta.Web.Products.KonnetIN/wwwroot/css/
├── konnect.css                    # Main entry point (import this!)
├── konnect-design-system.css      # Design tokens & base components
├── konnect-pages.css              # Page-specific styles
├── konnect-utilities.css          # Utility classes
└── README.md                      # CSS documentation
```

### Additional Files

```
Products/KonnectIN/DoWhatta.Web.Products.KonnetIN/
├── Pages/Features/
│   └── DesignSystemDemo.razor     # Demo page showcasing all components
├── Layout/
│   └── KonnetINMainLayout.razor   # Updated with CSS link
└── Documentation/
	└── CSS_IMPLEMENTATION_GUIDE.md  # This file
```

## 🚀 Installation

### Step 1: Verify Files

Ensure all CSS files are present in:
```
wwwroot/css/
```

### Step 2: Add CSS to Layout

The main layout file has already been updated:

```razor
<!-- KonnetINMainLayout.razor -->
@inherits LayoutComponentBase
@using Higgs.Blazor.Theme
@inject ThemeService iThemeservice

<HiggsTheme />

<!-- KonnectIN Design System Styles -->
<link href="css/konnect.css" rel="stylesheet" />

@Body
```

### Step 3: Test the Implementation

1. Run the application
2. Navigate to `/design-system-demo`
3. Verify all components are styled correctly

## 🎯 Quick Start

### Basic Page Structure

```razor
@page "/my-page"

<div class="konnect-container">
	<!-- Page Header -->
	<div class="konnect-section-header">
		<h1 class="konnect-display-1">Page Title</h1>
		<p class="konnect-body-large">Page description</p>
	</div>

	<!-- Content Section -->
	<section class="konnect-section">
		<div class="konnect-card">
			<div class="konnect-card-body">
				<p>Your content here</p>
			</div>
		</div>
	</section>
</div>
```

### Dashboard Example

```razor
@page "/dashboard"

<div class="konnect-dashboard">
	<div class="konnect-dashboard-header">
		<div>
			<h1 class="konnect-dashboard-title">Welcome Back!</h1>
			<p class="konnect-dashboard-subtitle">Here's what's happening today</p>
		</div>
	</div>

	<div class="konnect-dashboard-stats">
		<div class="konnect-stat-card">
			<div class="konnect-stat-icon">📊</div>
			<div class="konnect-stat-label">Total Revenue</div>
			<div class="konnect-stat-value">$@TotalRevenue</div>
			<div class="konnect-stat-change positive">+@PercentChange%</div>
		</div>
		<!-- Add more stat cards -->
	</div>
</div>
```

### Product Listing Example

```razor
@page "/products"

<div class="konnect-product-listing">
	<div class="konnect-product-grid">
		@foreach (var product in Products)
		{
			<div class="konnect-product-card">
				<img src="@product.ImageUrl" class="konnect-product-image" alt="@product.Name" />
				<div class="konnect-product-content">
					<h3 class="konnect-product-title">@product.Name</h3>
					<p class="konnect-product-description">@product.Description</p>
					<div class="konnect-product-footer">
						<span class="konnect-product-price">$@product.Price</span>
						<button class="konnect-btn konnect-btn-primary konnect-btn-sm"
								@onclick="() => AddToCart(product)">
							Add to Cart
						</button>
					</div>
				</div>
			</div>
		}
	</div>
</div>
```

## 🎨 Design Tokens

### Using CSS Variables

Always use CSS variables instead of hardcoded values:

```css
/* ❌ Don't do this */
.my-element {
	color: #C8102E;
	padding: 16px;
	border-radius: 12px;
}

/* ✅ Do this instead */
.my-element {
	color: var(--konnect-primary);
	padding: var(--konnect-space-base);
	border-radius: var(--konnect-radius-xl);
}
```

### Available Design Tokens

#### Colors
```css
--konnect-primary: #C8102E
--konnect-primary-dark: #8B2500
--konnect-primary-light: #E8441F
--konnect-accent: #F7941D
--konnect-gray-50 through --konnect-gray-900
```

#### Spacing
```css
--konnect-space-xs: 4px
--konnect-space-sm: 8px
--konnect-space-md: 12px
--konnect-space-base: 16px
--konnect-space-lg: 20px
--konnect-space-xl: 24px
--konnect-space-2xl: 32px
--konnect-space-3xl: 40px
--konnect-space-4xl: 48px
--konnect-space-5xl: 64px
```

#### Typography
```css
--konnect-text-xs: 12px
--konnect-text-sm: 14px
--konnect-text-base: 16px
--konnect-text-lg: 18px
--konnect-text-xl: 20px
--konnect-text-2xl: 24px
--konnect-text-3xl: 30px
--konnect-text-4xl: 32px
--konnect-text-5xl: 42px
```

## 🧩 Component Library

### Buttons

```html
<!-- Primary Button -->
<button class="konnect-btn konnect-btn-primary">Click Me</button>

<!-- Secondary Button -->
<button class="konnect-btn konnect-btn-secondary">Learn More</button>

<!-- With Size Modifiers -->
<button class="konnect-btn konnect-btn-primary konnect-btn-sm">Small</button>
<button class="konnect-btn konnect-btn-primary konnect-btn-lg">Large</button>
<button class="konnect-btn konnect-btn-primary konnect-btn-full">Full Width</button>
```

### Cards

```html
<div class="konnect-card">
	<div class="konnect-card-header">
		<h3 class="konnect-card-title">Card Title</h3>
		<p class="konnect-card-description">Description text</p>
	</div>
	<div class="konnect-card-body">
		Content goes here
	</div>
	<div class="konnect-card-footer">
		<button class="konnect-btn konnect-btn-primary">Action</button>
	</div>
</div>
```

### Forms

```html
<div class="konnect-input-group">
	<label class="konnect-label">Email</label>
	<input type="email" class="konnect-input" placeholder="you@example.com" />
</div>
```

### Alerts

```html
<div class="konnect-alert konnect-alert-success">
	<div class="konnect-alert-icon">✓</div>
	<div class="konnect-alert-content">
		<div class="konnect-alert-title">Success!</div>
		<div class="konnect-alert-message">Operation completed.</div>
	</div>
</div>
```

## 📱 Responsive Design

The design system is mobile-first with automatic responsive behavior:

- Grid columns stack on mobile
- Font sizes scale down appropriately
- Spacing adjusts for smaller screens
- Components adapt to touch interfaces

### Breakpoints

```css
/* Mobile */
@media (max-width: 480px) { }

/* Tablet */
@media (max-width: 768px) { }

/* Desktop */
@media (min-width: 769px) { }
```

## ♿ Accessibility

The design system includes:

- **Focus States**: Clear focus indicators for keyboard navigation
- **Color Contrast**: WCAG AA compliant color combinations
- **Screen Reader Support**: `.sr-only` class for screen reader content
- **Reduced Motion**: Respects user's motion preferences
- **Semantic HTML**: Proper use of HTML5 elements

## 🔧 Customization

### Creating Custom Components

When creating new components, follow these guidelines:

1. **Use Design Tokens**: Always reference CSS variables
2. **Follow Naming Convention**: Use `.konnect-*` prefix
3. **Include States**: Define hover, focus, active, disabled states
4. **Make it Responsive**: Test on all screen sizes
5. **Document Usage**: Add examples to the demo page

Example:

```css
.konnect-my-component {
	background: var(--konnect-white);
	padding: var(--konnect-space-lg);
	border-radius: var(--konnect-radius-xl);
	box-shadow: var(--konnect-shadow-md);
	transition: var(--konnect-transition-all);
}

.konnect-my-component:hover {
	box-shadow: var(--konnect-shadow-xl);
	transform: translateY(-2px);
}
```

## 📊 Performance Optimization

### Best Practices

1. **Minimize Custom CSS**: Use existing classes whenever possible
2. **Avoid !important**: Use proper specificity instead
3. **Lazy Load**: Import CSS only when needed
4. **Compress Assets**: Use minified CSS in production
5. **Cache Strategy**: Set appropriate cache headers

### Production Build

For production, consider:

```bash
# Minify CSS (if not done automatically)
# Combine files
# Remove unused CSS with PurgeCSS
```

## 🐛 Troubleshooting

### Styles Not Applying

1. Check CSS is linked in layout file
2. Verify CSS path is correct (`css/konnect.css`)
3. Clear browser cache
4. Check for conflicting styles from HiggsTheme

### Responsive Issues

1. Ensure viewport meta tag is present
2. Test on actual devices, not just browser resize
3. Use browser DevTools responsive mode
4. Check for fixed widths that prevent scaling

### Gradient Not Showing

Some browsers require vendor prefixes:

```css
background: -webkit-linear-gradient(135deg, #C8102E 0%, #E8441F 50%, #F7941D 100%);
background: linear-gradient(135deg, #C8102E 0%, #E8441F 50%, #F7941D 100%);
```

## 📚 Next Steps

### Immediate Tasks

1. ✅ CSS Design System Created
2. ⬜ Test all components on demo page
3. ⬜ Apply styles to existing pages (Dashboard, ProductListing, etc.)
4. ⬜ Create reusable Blazor components
5. ⬜ Update all pages to use design system classes

### Applying to Existing Pages

#### Dashboard Page
```razor
@page "/dashboard"

<div class="konnect-dashboard">
	<!-- Replace existing HTML with design system classes -->
</div>
```

#### Product Listing Page
```razor
@page "/products"

<div class="konnect-product-listing">
	<div class="konnect-product-grid">
		<!-- Map products -->
	</div>
</div>
```

#### Booking Page
```razor
@page "/booking"

<div class="konnect-booking-container">
	<div class="konnect-booking-steps">
		<!-- Booking wizard -->
	</div>
</div>
```

## 🔄 Migration to Higgs Components

Once CSS is stable, we'll create reusable Higgs Blazor components:

### Phase 1: Core Components (Week 1)
- HiggsKonnectButton
- HiggsKonnectCard
- HiggsKonnectInput
- HiggsKonnectBadge
- HiggsKonnectAlert

### Phase 2: Layout Components (Week 2)
- HiggsKonnectDashboard
- HiggsKonnectProductGrid
- HiggsKonnectStatCard
- HiggsKonnectNavbar

### Phase 3: Complex Components (Week 3)
- HiggsKonnectBookingWizard
- HiggsKonnectTaskList
- HiggsKonnectPartnerProfile
- HiggsKonnectModal

### Example Component Structure

```razor
<!-- HiggsKonnectButton.razor -->
<button class="konnect-btn @GetButtonClass() @Class"
		disabled="@Disabled"
		@onclick="OnClick">
	@if (!string.IsNullOrEmpty(Icon))
	{
		<i class="@Icon"></i>
	}
	@Text
	@ChildContent
</button>

@code {
	[Parameter] public string Text { get; set; }
	[Parameter] public string Icon { get; set; }
	[Parameter] public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
	[Parameter] public ButtonSize Size { get; set; } = ButtonSize.Default;
	[Parameter] public bool FullWidth { get; set; }
	[Parameter] public bool Disabled { get; set; }
	[Parameter] public string Class { get; set; }
	[Parameter] public EventCallback OnClick { get; set; }
	[Parameter] public RenderFragment ChildContent { get; set; }

	private string GetButtonClass()
	{
		var classes = new List<string>();

		classes.Add(Variant switch
		{
			ButtonVariant.Primary => "konnect-btn-primary",
			ButtonVariant.Secondary => "konnect-btn-secondary",
			ButtonVariant.Outline => "konnect-btn-outline",
			ButtonVariant.Ghost => "konnect-btn-ghost",
			_ => "konnect-btn-primary"
		});

		classes.Add(Size switch
		{
			ButtonSize.Small => "konnect-btn-sm",
			ButtonSize.Large => "konnect-btn-lg",
			_ => ""
		});

		if (FullWidth)
			classes.Add("konnect-btn-full");

		return string.Join(" ", classes.Where(c => !string.IsNullOrEmpty(c)));
	}
}
```

## 📞 Support & Resources

### Documentation
- **CSS Documentation**: `wwwroot/css/README.md`
- **Implementation Guide**: This file
- **Demo Page**: `/design-system-demo`

### References
- HiggsIdentityForm: `Higgs.Blazor/Components/Platform/Mobile/Identity/`
- Existing Theme: `Higgs.Blazor.Theme/wwwroot/appthemes/mobile/styles/`

### Getting Help
1. Check the demo page for examples
2. Review existing HiggsIdentityForm implementation
3. Consult design system documentation
4. Contact development team

## ✨ Summary

The KonnectIN Design System provides:

✅ **Comprehensive CSS Framework** with design tokens  
✅ **Reusable Component Classes** for consistent UI  
✅ **Page-Specific Styles** for Dashboard, Products, Booking  
✅ **Utility Classes** for rapid development  
✅ **Responsive Design** that works on all devices  
✅ **Accessibility Features** for inclusive UX  
✅ **Documentation** with examples and best practices  

**Next Action**: Start applying the design system to your existing pages or proceed with creating Higgs Blazor components!

---

**Version**: 1.0.0  
**Created**: 2024  
**Status**: ✅ CSS Complete - Ready for Component Development
