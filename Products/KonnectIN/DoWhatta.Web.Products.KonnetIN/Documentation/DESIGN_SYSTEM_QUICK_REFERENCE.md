# KonnectIN Design System - Quick Reference

## 🎨 Brand Colors

| Color | Hex | Variable | Usage |
|-------|-----|----------|-------|
| Konnect Red | `#C8102E` | `var(--konnect-primary)` | Primary actions, brand elements |
| Dark Red | `#8B2500` | `var(--konnect-primary-dark)` | Hover states, emphasis |
| Light Red | `#E8441F` | `var(--konnect-primary-light)` | Gradient middle |
| Orange | `#F7941D` | `var(--konnect-accent)` | Gradient end, accents |

## 🔤 Typography Scale

| Class | Size | Usage |
|-------|------|-------|
| `.konnect-display-1` | 42px | Hero titles |
| `.konnect-display-2` | 32px | Section headers |
| `.konnect-heading-1` | 30px | Page titles |
| `.konnect-heading-2` | 24px | Card titles |
| `.konnect-heading-3` | 20px | Subsections |
| `.konnect-body-large` | 18px | Intro text |
| `.konnect-body` | 16px | Default text |
| `.konnect-body-small` | 14px | Helper text |
| `.konnect-caption` | 12px | Labels, metadata |

## 🔘 Button Classes

```html
<!-- Variants -->
.konnect-btn-primary      <!-- Red gradient button -->
.konnect-btn-secondary    <!-- White with red border -->
.konnect-btn-outline      <!-- Gray outline -->
.konnect-btn-ghost        <!-- Transparent -->

<!-- Sizes -->
.konnect-btn-sm           <!-- Small button -->
.konnect-btn-lg           <!-- Large button -->
.konnect-btn-full         <!-- Full width -->
```

## 📦 Card Structure

```html
<div class="konnect-card">
	<div class="konnect-card-header">
		<h3 class="konnect-card-title">Title</h3>
		<p class="konnect-card-description">Description</p>
	</div>
	<div class="konnect-card-body">
		Content
	</div>
	<div class="konnect-card-footer">
		Actions
	</div>
</div>
```

## 📏 Spacing Utilities

| Class | Pixels | Usage |
|-------|--------|-------|
| `.konnect-mt-sm` | 8px | Margin top small |
| `.konnect-mt-md` | 12px | Margin top medium |
| `.konnect-mt-lg` | 20px | Margin top large |
| `.konnect-mt-xl` | 24px | Margin top extra large |
| `.konnect-mb-*` | Various | Margin bottom |
| `.konnect-p-*` | Various | Padding |

## 🎯 Common Patterns

### Dashboard Stat Card
```html
<div class="konnect-stat-card">
	<div class="konnect-stat-icon">📊</div>
	<div class="konnect-stat-label">METRIC NAME</div>
	<div class="konnect-stat-value">$12,345</div>
	<div class="konnect-stat-change positive">+12.5%</div>
</div>
```

### Product Card
```html
<div class="konnect-product-card">
	<img src="..." class="konnect-product-image" />
	<div class="konnect-product-content">
		<h3 class="konnect-product-title">Name</h3>
		<p class="konnect-product-description">Description</p>
		<div class="konnect-product-footer">
			<span class="konnect-product-price">$99</span>
			<button class="konnect-btn konnect-btn-primary konnect-btn-sm">
				Add
			</button>
		</div>
	</div>
</div>
```

### Alert Message
```html
<div class="konnect-alert konnect-alert-success">
	<div class="konnect-alert-icon">✓</div>
	<div class="konnect-alert-content">
		<div class="konnect-alert-title">Success!</div>
		<div class="konnect-alert-message">Message here</div>
	</div>
</div>
```

### Form Input
```html
<div class="konnect-input-group">
	<label class="konnect-label">Label</label>
	<input type="text" class="konnect-input" placeholder="..." />
</div>
```

## 🎨 Gradients

```css
/* Primary gradient (red to orange) */
background: var(--konnect-gradient-primary);

/* Subtle gradient (for backgrounds) */
background: var(--konnect-gradient-subtle);
```

## 📱 Grid Layout

```html
<!-- Auto-responsive grid -->
<div class="konnect-grid konnect-grid-2">  <!-- 2 columns -->
<div class="konnect-grid konnect-grid-3">  <!-- 3 columns -->
<div class="konnect-grid konnect-grid-4">  <!-- 4 columns -->

<!-- Product listing specific -->
<div class="konnect-product-grid">
	<!-- Auto-responsive, min 280px cards -->
</div>
```

## 🏷️ Badges

```html
<span class="konnect-badge konnect-badge-primary">NEW</span>
<span class="konnect-badge konnect-badge-success">ACTIVE</span>
<span class="konnect-badge konnect-badge-warning">PENDING</span>
<span class="konnect-badge konnect-badge-error">ERROR</span>
<span class="konnect-badge konnect-badge-outline">DRAFT</span>
```

## 🎭 Layout Classes

```css
.konnect-container         /* Max-width 1200px, centered */
.konnect-section          /* Vertical section padding */
.konnect-section-header   /* Centered section header */
.konnect-flex             /* Flexbox container */
.konnect-flex-center      /* Center items */
.konnect-flex-between     /* Space between */
```

## 📊 Progress Bar

```html
<div class="konnect-progress-label">
	<span>Progress</span>
	<span>75%</span>
</div>
<div class="konnect-progress">
	<div class="konnect-progress-bar" style="width: 75%"></div>
</div>
```

## 👤 Avatar

```html
<div class="konnect-avatar">JD</div>
<div class="konnect-avatar konnect-avatar-sm">SM</div>
<div class="konnect-avatar konnect-avatar-lg">AK</div>

<!-- Avatar group -->
<div class="konnect-avatar-group">
	<div class="konnect-avatar">JD</div>
	<div class="konnect-avatar">SM</div>
	<div class="konnect-avatar">+5</div>
</div>
```

## 🎚️ Shadows

```css
.konnect-shadow-sm        /* Subtle shadow */
.konnect-shadow-md        /* Medium shadow */
.konnect-shadow-lg        /* Large shadow */
.konnect-shadow-xl        /* Extra large shadow */
```

## 🔄 Border Radius

```css
.konnect-rounded-sm       /* 6px */
.konnect-rounded-md       /* 8px */
.konnect-rounded-lg       /* 10px */
.konnect-rounded-xl       /* 12px */
.konnect-rounded-full     /* Circular */
```

## 🎯 Page Templates

### Dashboard
```html
<div class="konnect-dashboard">
	<div class="konnect-dashboard-header">...</div>
	<div class="konnect-dashboard-stats">...</div>
</div>
```

### Product Listing
```html
<div class="konnect-product-listing">
	<div class="konnect-product-grid">...</div>
</div>
```

### Booking
```html
<div class="konnect-booking-container">
	<div class="konnect-booking-steps">...</div>
	<div class="konnect-booking-form">...</div>
</div>
```

### Partner Profile
```html
<div class="konnect-partner-container">
	<div class="konnect-partner-header">...</div>
	<div class="konnect-partner-info-grid">...</div>
</div>
```

## 🛠️ Utility Classes

```css
/* Text alignment */
.konnect-text-left
.konnect-text-center
.konnect-text-right

/* Width */
.konnect-w-full           /* 100% width */

/* Display */
.konnect-hidden
.konnect-block

/* Background */
.konnect-bg-primary
.konnect-bg-gradient
.konnect-bg-white
.konnect-bg-gray-50

/* Text color */
.konnect-text-brand       /* Red color */
.konnect-text-gradient    /* Gradient text */
```

## 💡 Pro Tips

1. **Always use design tokens**: `var(--konnect-*)` instead of hardcoded values
2. **Combine classes**: Mix component + utility classes
3. **Mobile first**: Test on small screens first
4. **Use semantic HTML**: `<button>`, `<nav>`, `<header>`, etc.
5. **Check demo page**: `/design-system-demo` for examples

## 🔗 Quick Links

- **Full Documentation**: `wwwroot/css/README.md`
- **Implementation Guide**: `Documentation/CSS_IMPLEMENTATION_GUIDE.md`
- **Demo Page**: Navigate to `/design-system-demo`
- **CSS Files**: `wwwroot/css/konnect.css`

## 📋 Checklist for New Pages

- [ ] Use `.konnect-container` or page-specific container
- [ ] Apply typography classes (`.konnect-heading-*`, `.konnect-body`)
- [ ] Use `.konnect-btn` classes for buttons
- [ ] Wrap content in `.konnect-card` where appropriate
- [ ] Apply spacing utilities (`.konnect-mt-*`, `.konnect-mb-*`)
- [ ] Test on mobile devices
- [ ] Verify keyboard navigation works
- [ ] Check color contrast

---

**Quick Start**: Import `css/konnect.css` in your layout and start using classes!
