# HiggsFormBuilder RenderMode Quick Reference

## ?? Quick Start

### For Mobile Apps (Konnet, StoreWings) - No Changes Needed
```razor
@* Default Mobile rendering - works as before *@
<HiggsFormBuilder TField="HiggsField"
                  FormBuilderType="@HiggsFormBuilderType.Form"
                  Field="@myField">
</HiggsFormBuilder>
```

### For DoWhatta Studio - Use Web Mode
```razor
@* Explicit Web rendering for Studio *@
<HiggsFormBuilder TField="HiggsField"
                  FormBuilderType="@HiggsFormBuilderType.Form"
                  Field="@myField"
                  RenderMode="@FormBuilderRenderMode.Web">
</HiggsFormBuilder>
```

## ?? Component Support Matrix

| Component | Mobile ? | Web ? | Notes |
|-----------|---------|--------|-------|
| TextBox | ? | ? | SSN/Phone formatting |
| TextArea | ? | ? | Character counter |
| DropDown | ? | ? | All modes supported |
| MaskedInput | ? | ? | Date/Phone masks |
| Question | ? | ? | Button/Radio/Checkbox |
| DatePicker | ? | ? | Date/DateTime |
| ToggleSwitch | ? | ? | iOS/Bootstrap switch |
| FileUpload | ? | ? | Upload/DropArea |
| SignaturePad | ? | ? | Canvas drawing |
| HtmlViewer | ? | ? | Sanitized HTML |
| Button | ? | ? | All styles |

## ?? Styling Differences

### Mobile (Sticky Theme)
- Custom classes: `input-style`, `has-icon`, `color-highlight`
- iOS-style switches
- Card-based layouts
- Touch-optimized

### Web (Nowa/Bootstrap Theme)
- Bootstrap 5: `form-control`, `form-label`, `form-check`
- Standard switches
- Clean, minimal layouts
- Desktop-optimized

## ?? Common Scenarios

### Scenario 1: Properties Panel in Studio
```razor
<HiggsInspectorPanel>
    <PropertiesTemplate Context="item">
        <HiggsFormBuilder TField="HiggsField"
                          FormBuilderType="@HiggsFormBuilderType.Collection"
                          DataSource="@LoadedFields"
                          RenderMode="@FormBuilderRenderMode.Web">
        </HiggsFormBuilder>
    </PropertiesTemplate>
</HiggsInspectorPanel>
```

### Scenario 2: Dynamic Field Rendering
```razor
@foreach (var field in fields)
{
    <HiggsFormBuilder TField="HiggsField"
                      FormBuilderType="@HiggsFormBuilderType.Form"
                      Field="@field"
                      RenderMode="@currentMode">
    </HiggsFormBuilder>
}

@code {
    private FormBuilderRenderMode currentMode = 
        IsStudioApp ? FormBuilderRenderMode.Web : FormBuilderRenderMode.Mobile;
}
```

### Scenario 3: Individual Control with RenderMode
```razor
@* If using controls directly (not via FormBuilder) *@
<HiggsTexBox Field="@field" 
             RenderMode="@FormBuilderRenderMode.Web" />

<HiggsDropDown TValue="string" 
               Field="@field"
               RenderMode="@FormBuilderRenderMode.Web" />
```

## ?? Important Notes

1. **Default is Mobile** - Preserves existing functionality
2. **Explicit Web Mode** - Only specify for Studio/Desktop apps
3. **All Children Inherit** - FormBuilder passes RenderMode to all controls
4. **CSS Must Match** - Ensure correct theme CSS is loaded

## ?? Troubleshooting

### Problem: Controls look wrong in Studio
**Solution:** Make sure you're passing `RenderMode="@FormBuilderRenderMode.Web"`

### Problem: Mobile app styles changed
**Solution:** Mobile apps should NOT specify RenderMode (let it default to Mobile)

### Problem: Namespace errors
**Solution:** Add `@using Higgs.Blazor.Components.Platform.Builder` to _Imports.razor

## ?? Related Documentation

- `RENDERMODE_IMPLEMENTATION_SUMMARY.md` - Full implementation details
- `FormBuilderRenderMode.cs` - Enum definition
- `ARCHITECTURE_GUIDE.md` - Overall architecture

---

**Need Help?** Check the full implementation summary or architecture guide.
