# KonnectIN Design System - CSS Documentation

## Overview
The KonnectIN Design System is a comprehensive CSS framework built to provide a consistent, modern, and accessible user interface for the KonnectIN Blazor application. It follows the HiggsIdentityForm design language with Konnect brand identity.

## 📁 File Structure

```
wwwroot/css/
├── konnect.css                    # Main entry point (import this)
├── konnect-design-system.css      # Core design tokens & base components
├── konnect-pages.css              # Page-specific styles
└── konnect-utilities.css          # Utility classes & helpers
```

## 🎨 Design Tokens

### Brand Colors
```css
--konnect-primary: #C8102E         /* Konnect Red */
--konnect-primary-dark: #8B2500    /* Dark Red */
--konnect-primary-light: #E8441F   /* Light Red */
--konnect-accent: #F7941D          /* Orange Accent */
```

### Gradients
```css
--konnect-gradient-primary: linear-gradient(135deg, #C8102E 0%, #E8441F 50%, #F7941D 100%)
--konnect-gradient-subtle: linear-gradient(135deg, rgba(200, 16, 46, 0.1) 0%, rgba(247, 148, 29, 0.1) 100%)
```

### Typography
- **Font Family**: System fonts (-apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, etc.)
- **Font Sizes**: xs (12px) to 5xl (42px)
- **Font Weights**: 300 (light) to 800 (extrabold)
- **Line Heights**: tight (1.2) to loose (1.75)

### Spacing
- **Scale**: xs (4px) to 5xl (64px)
- **Usage**: Padding, margins, gaps

### Border Radius
- **sm**: 6px
- **md**: 8px
- **lg**: 10px
- **xl**: 12px
- **2xl**: 16px
- **3xl**: 20px
- **full**: 9999px (circular)

## 🧩 Component Classes

### Typography Classes

```html
<h1 class="konnect-display-1">Display Title</h1>
<h2 class="konnect-heading-1">Section Heading</h2>
<p class="konnect-body">Regular body text</p>
<span class="konnect-caption">Small caption text</span>
<span class="konnect-text-brand">Brand colored text</span>
<span class="konnect-text-gradient">Gradient text effect</span>
```

### Buttons

```html
<!-- Primary Button -->
<button class="konnect-btn konnect-btn-primary">
	Click Me
</button>

<!-- Secondary Button -->
<button class="konnect-btn konnect-btn-secondary">
	Learn More
</button>

<!-- Outline Button -->
<button class="konnect-btn konnect-btn-outline">
	Cancel
</button>

<!-- Ghost Button -->
<button class="konnect-btn konnect-btn-ghost">
	Link Style
</button>

<!-- Size Modifiers -->
<button class="konnect-btn konnect-btn-primary konnect-btn-sm">Small</button>
<button class="konnect-btn konnect-btn-primary konnect-btn-lg">Large</button>
<button class="konnect-btn konnect-btn-primary konnect-btn-full">Full Width</button>
```

### Cards

```html
<div class="konnect-card">
	<div class="konnect-card-header">
		<h3 class="konnect-card-title">Card Title</h3>
		<p class="konnect-card-description">Card description text</p>
	</div>
	<div class="konnect-card-body">
		<!-- Card content -->
	</div>
	<div class="konnect-card-footer">
		<!-- Card actions -->
	</div>
</div>
```

### Form Elements

```html
<div class="konnect-input-group">
	<label class="konnect-label">Email Address</label>
	<input type="email" class="konnect-input" placeholder="you@example.com" />
</div>

<!-- Input with Icon -->
<div class="konnect-input-group">
	<i class="konnect-input-icon fa fa-search"></i>
	<input type="text" class="konnect-input konnect-input-with-icon" placeholder="Search..." />
</div>
```

### Badges

```html
<span class="konnect-badge konnect-badge-primary">New</span>
<span class="konnect-badge konnect-badge-success">Active</span>
<span class="konnect-badge konnect-badge-warning">Pending</span>
<span class="konnect-badge konnect-badge-error">Error</span>
<span class="konnect-badge konnect-badge-outline">Draft</span>
```

### Alerts

```html
<div class="konnect-alert konnect-alert-success">
	<div class="konnect-alert-icon">✓</div>
	<div class="konnect-alert-content">
		<div class="konnect-alert-title">Success!</div>
		<div class="konnect-alert-message">Your changes have been saved.</div>
	</div>
</div>
```

## 📄 Page-Specific Styles

### Dashboard

```html
<div class="konnect-dashboard">
	<div class="konnect-dashboard-header">
		<div>
			<h1 class="konnect-dashboard-title">Dashboard</h1>
			<p class="konnect-dashboard-subtitle">Welcome back!</p>
		</div>
	</div>

	<div class="konnect-dashboard-stats">
		<div class="konnect-stat-card">
			<div class="konnect-stat-icon">📊</div>
			<div class="konnect-stat-label">Total Sales</div>
			<div class="konnect-stat-value">$12,345</div>
			<div class="konnect-stat-change positive">+12.5%</div>
		</div>
	</div>
</div>
```

### Product Listing

```html
<div class="konnect-product-listing">
	<div class="konnect-product-grid">
		<div class="konnect-product-card">
			<img src="product.jpg" class="konnect-product-image" />
			<div class="konnect-product-content">
				<h3 class="konnect-product-title">Product Name</h3>
				<p class="konnect-product-description">Product description...</p>
				<div class="konnect-product-footer">
					<span class="konnect-product-price">$99.99</span>
					<button class="konnect-btn konnect-btn-primary konnect-btn-sm">
						Add to Cart
					</button>
				</div>
			</div>
		</div>
	</div>
</div>
```

### Booking Flow

```html
<div class="konnect-booking-container">
	<div class="konnect-booking-header">
		<h1>Book Your Service</h1>
	</div>

	<div class="konnect-booking-steps">
		<div class="konnect-booking-step active">
			<div class="konnect-booking-step-circle">1</div>
			<div class="konnect-booking-step-label">Select Service</div>
		</div>
		<div class="konnect-booking-step">
			<div class="konnect-booking-step-circle">2</div>
			<div class="konnect-booking-step-label">Choose Date</div>
		</div>
		<div class="konnect-booking-step">
			<div class="konnect-booking-step-circle">3</div>
			<div class="konnect-booking-step-label">Confirm</div>
		</div>
	</div>

	<div class="konnect-booking-form">
		<!-- Booking form content -->
	</div>
</div>
```

## 🛠️ Utility Classes

### Spacing

```html
<!-- Margin Top -->
<div class="konnect-mt-sm">Small margin top</div>
<div class="konnect-mt-lg">Large margin top</div>

<!-- Margin Bottom -->
<div class="konnect-mb-md">Medium margin bottom</div>

<!-- Padding -->
<div class="konnect-p-xl">Extra large padding</div>
```

### Layout

```html
<!-- Flexbox -->
<div class="konnect-flex konnect-flex-center">Centered content</div>
<div class="konnect-flex konnect-flex-between">Space between</div>

<!-- Grid -->
<div class="konnect-grid konnect-grid-3">
	<div>Item 1</div>
	<div>Item 2</div>
	<div>Item 3</div>
</div>
```

### Colors & Backgrounds

```html
<div class="konnect-bg-gradient">Gradient background</div>
<div class="konnect-bg-white">White background</div>
<div class="konnect-bg-gray-50">Light gray background</div>
```

### Shadows

```html
<div class="konnect-shadow-md">Medium shadow</div>
<div class="konnect-shadow-xl">Extra large shadow</div>
```

### Border Radius

```html
<div class="konnect-rounded-md">Medium rounded corners</div>
<div class="konnect-rounded-full">Fully rounded (circle/pill)</div>
```

## 📱 Responsive Design

The design system is mobile-first and includes responsive breakpoints:

- **Mobile**: < 480px
- **Tablet**: 481px - 768px
- **Desktop**: > 768px

Grid columns automatically stack on mobile devices.

## ♿ Accessibility Features

- **Focus States**: Clear focus indicators for keyboard navigation
- **High Contrast**: Support for high contrast mode
- **Reduced Motion**: Respects user's motion preferences
- **Screen Reader**: `.sr-only` class for screen reader content
- **ARIA**: Semantic HTML and ARIA attributes support

## 🚀 Usage in Blazor

### In Layout File

```razor
<!-- KonnetINMainLayout.razor -->
@inherits LayoutComponentBase
@using Higgs.Blazor.Theme
@inject ThemeService iThemeservice

<HiggsTheme />

<!-- Add KonnectIN styles -->
<link href="css/konnect.css" rel="stylesheet" />

@Body
```

### In Component

```razor
<div class="konnect-dashboard">
	<div class="konnect-dashboard-header">
		<h1 class="konnect-dashboard-title">@Title</h1>
	</div>

	<div class="konnect-card">
		<div class="konnect-card-body">
			@ChildContent
		</div>
	</div>
</div>

@code {
	[Parameter] public string Title { get; set; }
	[Parameter] public RenderFragment ChildContent { get; set; }
}
```

## 🎯 Best Practices

1. **Use Design Tokens**: Always use CSS variables instead of hardcoded values
2. **Combine Classes**: Mix component and utility classes for flexibility
3. **Mobile First**: Design for mobile, enhance for desktop
4. **Semantic HTML**: Use proper HTML elements (button, nav, header, etc.)
5. **Accessibility**: Always include alt text, labels, and ARIA attributes
6. **Performance**: Minimize custom CSS, use existing classes

## 🔄 Migration from Old Styles

If migrating from existing styles:

1. Replace hardcoded colors with `var(--konnect-*)` variables
2. Replace custom button styles with `.konnect-btn` classes
3. Use spacing utilities instead of inline margins/paddings
4. Replace custom cards with `.konnect-card` structure

## 📚 Examples

See the `/Documentation` folder for complete examples:
- Dashboard layouts
- Product listing grids
- Booking flows
- Partner profiles
- Task management

## 🤝 Contributing

When adding new components:
1. Follow existing naming conventions
2. Use design tokens
3. Include hover/focus states
4. Test on mobile devices
5. Document with examples

## 📞 Support

For questions or issues with the design system:
- Check the examples in `/Documentation`
- Review HiggsIdentityForm implementation
- Contact the development team

---

**Version**: 1.0.0  
**Last Updated**: 2024  
**Maintained By**: KonnectIN Development Team
