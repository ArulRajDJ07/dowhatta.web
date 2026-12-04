# Migration Guide: LayoutManagerService

## Overview

This guide helps you migrate from the old product-specific services (`LoadingService` and `BreadcrumbService`) to the new centralized `LayoutManagerService` in `Higgs.Blazor.Foundation`.

## Why Migrate?

? **Single Service** - One service instead of two separate services  
? **Reusable Across Products** - Located in Higgs.Blazor.Foundation  
? **Better API** - More intuitive method names  
? **Industry Standard** - Follows common patterns (Manager pattern)  
? **Better Documentation** - Comprehensive XML comments  
? **More Features** - Separate events for loading vs breadcrumb changes  

## Quick Reference

### Service Registration

**Old:**
```csharp
builder.Services.AddScoped<LoadingService>();
builder.Services.AddScoped<BreadcrumbService>();
```

**New:**
```csharp
using Higgs.Blazor.Foundation.Services;

builder.Services.AddScoped<LayoutManagerService>();
```

### Using Statements

**Old:**
```csharp
@using DoWhatta.Web.Products.Studio.Services
@inject LoadingService LoadingService
@inject BreadcrumbService BreadcrumbService
```

**New:**
```csharp
@using Higgs.Blazor.Foundation.Services
@inject LayoutManagerService LayoutManager
```

### API Changes

| Old API | New API | Notes |
|---------|---------|-------|
| `LoadingService.Show(msg, progress)` | `LayoutManager.ShowLoading(msg, progress)` | More descriptive name |
| `LoadingService.UpdateProgress(msg, progress)` | `LayoutManager.UpdateLoadingProgress(msg, progress)` | More descriptive name |
| `LoadingService.Hide()` | `LayoutManager.HideLoading()` | More descriptive name |
| `BreadcrumbService.SetBreadcrumb(title, actions)` | `LayoutManager.SetBreadcrumb(title, actions)` | Same method name |
| `BreadcrumbService.ClearBreadcrumb()` | `LayoutManager.ClearBreadcrumb()` | Same method name |
| N/A | `LayoutManager.SetBreadcrumbActions(actions)` | New method |
| N/A | `LayoutManager.Reset()` | New method |

### Property Changes

| Old Property | New Property |
|-------------|--------------|
| `LoadingService.IsLoading` | `LayoutManager.IsLoading` |
| `LoadingService.Message` | `LayoutManager.LoadingMessage` |
| `LoadingService.Progress` | `LayoutManager.LoadingProgress` |
| `LoadingService.CustomContent` | `LayoutManager.CustomLoadingContent` |
| `BreadcrumbService.Title` | `LayoutManager.BreadcrumbTitle` |
| `BreadcrumbService.ActionButtons` | `LayoutManager.BreadcrumbActions` |

### Event Changes

| Old Event | New Event | Notes |
|-----------|-----------|-------|
| `LoadingService.OnChange` | `LayoutManager.OnLoadingStateChanged` | Specific event |
| `BreadcrumbService.OnChange` | `LayoutManager.OnBreadcrumbChanged` | Specific event |
| N/A | `LayoutManager.OnStateChanged` | Combined event for both |

## Step-by-Step Migration

### Step 1: Update Service Registration

**File: `Program.cs`**

```diff
+ using Higgs.Blazor.Foundation.Services;

  builder.Services.AddScoped<ThemeService>();
  builder.Services.AddScoped<IStudio, StudioServices>();
- builder.Services.AddScoped<LoadingService>();
- builder.Services.AddScoped<BreadcrumbService>();
+ builder.Services.AddScoped<LayoutManagerService>();
```

### Step 2: Update Layout Component

**File: `StudioLayout.razor` or your main layout**

```diff
  @inject ThemeService iThemeService
- @inject LoadingService LoadingService
- @inject BreadcrumbService BreadcrumbService
+ @inject LayoutManagerService LayoutManager

+ @using Higgs.Blazor.Foundation.Services

- @if (LoadingService.IsLoading)
+ @if (LayoutManager.IsLoading)
  {
      <HiggsLoader Type="HiggsLoaderType.FullPage"
                   Size="HiggsLoaderSize.Large"
-                  Message="@LoadingService.Message"
+                  Message="@LayoutManager.LoadingMessage"
                   ShowProgress="true"
-                  Progress="@LoadingService.Progress">
+                  Progress="@LayoutManager.LoadingProgress">
          <CustomContent>
-             @if (LoadingService.CustomContent != null)
+             @if (LayoutManager.CustomLoadingContent != null)
              {
-                 @LoadingService.CustomContent
+                 @LayoutManager.CustomLoadingContent
              }
          </CustomContent>
      </HiggsLoader>
  }
  
  <apptitle>
-     <StudioBreadcrumb Title="@BreadcrumbService.Title"
+     <StudioBreadcrumb Title="@LayoutManager.BreadcrumbTitle"
-                       ActionButtons="@BreadcrumbService.ActionButtons" />
+                       ActionButtons="@LayoutManager.BreadcrumbActions" />
  </apptitle>

  @code {
      protected override void OnInitialized()
      {
-         LoadingService.OnChange += StateHasChanged;
-         BreadcrumbService.OnChange += StateHasChanged;
+         LayoutManager.OnStateChanged += StateHasChanged;
      }

      public void Dispose()
      {
-         LoadingService.OnChange -= StateHasChanged;
-         BreadcrumbService.OnChange -= StateHasChanged;
+         LayoutManager.OnStateChanged -= StateHasChanged;
      }
  }
```

### Step 3: Update Page Components

**File: `HierarchyBuilderPage.razor` or your pages**

```diff
- @using DoWhatta.Web.Products.Studio.Services
+ @using Higgs.Blazor.Foundation.Services
- @inject LoadingService LoadingService
- @inject BreadcrumbService BreadcrumbService
+ @inject LayoutManagerService LayoutManager

  @code {
      protected override async Task OnAfterRenderAsync(bool firstRender)
      {
          if (firstRender)
          {
-             LoadingService.Show("Initializing...", 0);
+             LayoutManager.ShowLoading("Initializing...", 0);
              
              try
              {
-                 LoadingService.UpdateProgress("Loading products...", 30);
+                 LayoutManager.UpdateLoadingProgress("Loading products...", 30);
                  await LoadProductsFromAPI();
              }
              finally
              {
-                 LoadingService.Hide();
+                 LayoutManager.HideLoading();
                  UpdateBreadcrumb();
              }
          }
      }

      private void UpdateBreadcrumb()
      {
-         BreadcrumbService.SetBreadcrumb("Studio Builder", actions);
+         LayoutManager.SetBreadcrumb("Studio Builder", actions);
      }

      public void Dispose()
      {
-         BreadcrumbService.ClearBreadcrumb();
+         LayoutManager.ClearBreadcrumb();
      }
  }
```

## Advanced Migration Scenarios

### Scenario 1: Selective Event Subscription

If you were subscribing to events separately:

**Old:**
```csharp
protected override void OnInitialized()
{
    LoadingService.OnChange += HandleLoadingChange;
    BreadcrumbService.OnChange += HandleBreadcrumbChange;
}
```

**New (Option 1 - Separate Events):**
```csharp
protected override void OnInitialized()
{
    LayoutManager.OnLoadingStateChanged += HandleLoadingChange;
    LayoutManager.OnBreadcrumbChanged += HandleBreadcrumbChange;
}
```

**New (Option 2 - Combined Event):**
```csharp
protected override void OnInitialized()
{
    LayoutManager.OnStateChanged += StateHasChanged;
}
```

### Scenario 2: Custom Loading Content

No changes needed - same RenderFragment approach:

```csharp
// Works the same in both versions
LayoutManager.ShowLoading("Processing...", 50,
    @<div>
        <h3>Custom Loading Content</h3>
    </div>
);
```

### Scenario 3: Progressive Loading

**Old:**
```csharp
LoadingService.Show("Starting...", 0);
LoadingService.UpdateProgress("Loading...", 50);
LoadingService.UpdateProgress("Complete!", 100);
LoadingService.Hide();
```

**New:**
```csharp
LayoutManager.ShowLoading("Starting...", 0);
LayoutManager.UpdateLoadingProgress("Loading...", 50);
LayoutManager.UpdateLoadingProgress("Complete!", 100);
LayoutManager.HideLoading();
```

## Testing Your Migration

### 1. Check Service Registration

Ensure only `LayoutManagerService` is registered:

```csharp
// In Program.cs - should see:
builder.Services.AddScoped<LayoutManagerService>();

// Should NOT see:
// builder.Services.AddScoped<LoadingService>();
// builder.Services.AddScoped<BreadcrumbService>();
```

### 2. Search for Old References

Search your codebase for:
- `LoadingService` ? Should be replaced with `LayoutManagerService`
- `BreadcrumbService` ? Should be replaced with `LayoutManagerService`
- `.Show(` ? Should be `.ShowLoading(`
- `.UpdateProgress(` ? Should be `.UpdateLoadingProgress(`
- `.Hide()` ? Should be `.HideLoading()`

### 3. Build and Test

```bash
dotnet build
```

Run your application and test:
- Initial page load with loading indicator
- Breadcrumb updates on navigation
- Loading progress updates
- Breadcrumb action buttons

## Common Issues and Solutions

### Issue 1: "Service not registered"

**Error:**
```
InvalidOperationException: Unable to resolve service for type 'LayoutManagerService'
```

**Solution:**
Ensure service is registered in `Program.cs`:
```csharp
builder.Services.AddScoped<LayoutManagerService>();
```

### Issue 2: "Namespace not found"

**Error:**
```
The type or namespace name 'LayoutManagerService' could not be found
```

**Solution:**
Add using statement:
```csharp
@using Higgs.Blazor.Foundation.Services
```

### Issue 3: "Event handlers not firing"

**Problem:**
UI not updating when state changes.

**Solution:**
Ensure you're subscribing to events:
```csharp
protected override void OnInitialized()
{
    LayoutManager.OnStateChanged += StateHasChanged;
}
```

### Issue 4: "Memory leak warning"

**Problem:**
Event handlers causing memory leaks.

**Solution:**
Always unsubscribe in Dispose:
```csharp
public void Dispose()
{
    LayoutManager.OnStateChanged -= StateHasChanged;
}
```

## Rollback Plan

If you need to rollback:

1. Restore old service files:
   - `LoadingService.cs`
   - `BreadcrumbService.cs`

2. Update `Program.cs`:
   ```csharp
   builder.Services.AddScoped<LoadingService>();
   builder.Services.AddScoped<BreadcrumbService>();
   ```

3. Revert component changes using git:
   ```bash
   git checkout HEAD -- StudioLayout.razor
   git checkout HEAD -- HierarchyBuilderPage.razor
   ```

## Benefits After Migration

? **Cleaner Code** - One injection instead of two  
? **Better Naming** - More descriptive method names  
? **More Flexible** - Can subscribe to specific or combined events  
? **Reusable** - Other products can use the same service  
? **Better Documented** - XML comments for IntelliSense  
? **Future-Proof** - Centralized in foundation library  

## Support

For questions or issues during migration:
1. Check the comprehensive [README.md](./README.md)
2. Review the XML documentation in `LayoutManagerService.cs`
3. Contact the Higgs.Blazor team

## Checklist

Use this checklist to track your migration:

- [ ] Updated `Program.cs` to register `LayoutManagerService`
- [ ] Removed old service registrations
- [ ] Updated layout component using statements
- [ ] Updated layout component injections
- [ ] Updated layout component loading checks
- [ ] Updated layout component breadcrumb rendering
- [ ] Updated layout component event subscriptions
- [ ] Updated layout component Dispose method
- [ ] Updated all page components using statements
- [ ] Updated all page components injections
- [ ] Updated all page loading method calls
- [ ] Updated all page breadcrumb method calls
- [ ] Updated all page Dispose methods
- [ ] Removed old `LoadingService.cs` file (if in product folder)
- [ ] Removed old `BreadcrumbService.cs` file (if in product folder)
- [ ] Tested build successfully
- [ ] Tested loading indicators
- [ ] Tested breadcrumb updates
- [ ] Tested breadcrumb action buttons
- [ ] Verified no memory leaks (event handlers disposed)

## Migration Complete! ??

Once you've completed all steps and your application works correctly, your migration is complete. The new service provides better organization, reusability, and follows industry best practices.
