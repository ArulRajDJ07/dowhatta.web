# Workflow Copy Feature with Field Highlighting

## Overview
Added a copy workflow feature that helps users identify and update fields that typically need to be changed when reusing a workflow definition.

## Features Added

### 1. **Copy Workflow JSON** (Standard)
- **Button**: Copy icon in JSON Preview panel
- **Function**: `CopyWorkflowJson()`
- **Behavior**: Copies the complete workflow JSON to clipboard as-is

### 2. **Copy Workflow with Highlights** (Recommended for Reuse)
- **Button**: Copy icon with star badge (?) in JSON Preview panel
- **Function**: `CopyWorkflowJsonWithHighlights()`
- **Behavior**: Copies the workflow JSON with TODO comments marking fields that typically need updating
- **Visual Indicator**: Gold/yellow gradient background with star icon overlay

### 3. **Download Workflow JSON**
- **Button**: Download icon in JSON Preview panel
- **Function**: `DownloadWorkflowJson()`
- **Behavior**: Downloads the workflow as a JSON file with naming pattern: `workflow-{NodeTypeName}-{NodeId}.json`

## Fields Automatically Highlighted

When using "Copy with Highlights", the following fields are marked with `// TODO: Update` comments:

| Field Name | Common Use Case | Example |
|------------|-----------------|---------|
| `PageSectionId` | References to specific page sections | `"PageSectionId": "1022" // TODO: Update PageSectionId` |
| `ProductId` | Product identifier | `"ProductId": "4" // TODO: Update ProductId` |
| `FeatureID` | Feature identifier | `"FeatureID": "1002" // TODO: Update FeatureID` |
| `pageId` | Page reference (lowercase) | `"pageId": "123" // TODO: Update pageId` |
| `pageSectionId` | Section reference (camelCase) | `"pageSectionId": "456" // TODO: Update pageSectionId` |
| `EntityID` | Generic entity reference | `"EntityID": "789" // TODO: Update EntityID` |

## Example Output

### Original Workflow JSON:
```json
{
  "stage": "Draft",
  "events": {
    "OnLoad": [
      {
        "actionType": "onrender",
        "parameters": {
          "PageSectionId": "1022",
          "mode": "internal",
          "url": "pagefield/{PageSectionId}/pagesection"
        }
      }
    ]
  }
}
```

### With Highlights Enabled:
```json
{
  "stage": "Draft",
  "events": {
    "OnLoad": [
      {
        "actionType": "onrender",
        "parameters": {
          "PageSectionId": "1022", // TODO: Update PageSectionId
          "mode": "internal",
          "url": "pagefield/{PageSectionId}/pagesection"
        }
      }
    ]
  }
}
```

## Implementation Details

### Files Modified

1. **StudioWorkflowBuilder.razor**
   - Added `CopyWorkflowJson()` - Full implementation with clipboard API
   - Added `CopyWorkflowJsonWithHighlights()` - Copies with field markers
   - Added `GetWorkflowJsonWithHighlights()` - Generates JSON with comments
   - Added `AddHighlightComments()` - Inserts TODO comments for specific fields
   - Updated `DownloadWorkflowJson()` - Downloads workflow as file
   - Added new button in JSON Preview panel with star icon
   - Added `EnableCopyWithHighlights` flag for feature toggle

2. **Higgs-Theme.js**
   - Added `window.downloadFile()` function for client-side file downloads
   - Handles base64 to blob conversion
   - Creates temporary download link

3. **workflow-builder.css**
   - Added styling for the special copy button with star icon
   - Gold/yellow gradient background on copy-with-highlights button
   - Dark theme support for all new buttons
   - Star icon styling with drop-shadow

### JavaScript Dependencies

The feature uses the browser's Clipboard API:
```javascript
await JSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", json);
```

No additional libraries required.

## Usage Instructions

### For Users:

1. **Open Workflow Builder** for any Product, Feature, or Page
2. **Show JSON Preview** - Click the "Show JSON" button in the toolbar
3. **Choose Copy Method**:
   - **Standard Copy**: Click the plain copy icon for exact JSON
   - **Copy with Highlights** ?: Click the starred copy icon to get JSON with TODO markers
4. **Paste** the JSON into your editor
5. **Search for** `// TODO:` comments to find fields needing updates
6. **Update** the marked values as needed
7. **Paste back** the modified JSON using the "Edit JSON" feature

### For Developers:

To add more fields to highlight:
```csharp
// In AddHighlightComments() method
var fieldsToHighlight = new Dictionary<string, string>
{
    { "\"FieldName\"", "// TODO: Update FieldName" },
    // Add more fields here
};
```

## Future Enhancements

Potential improvements for this feature:

1. **Visual Highlighting**: Syntax highlighting of TODO comments in the preview
2. **Smart Detection**: Analyze workflow to detect which fields actually need updating
3. **Interactive Mode**: Click on highlighted fields to edit directly
4. **Template System**: Save workflows as reusable templates with parameter placeholders
5. **Validation**: Check if marked fields have been updated before saving
6. **Bulk Replace**: Find and replace all instances of a field value at once

## Browser Compatibility

- ? Chrome/Edge 63+
- ? Firefox 53+
- ? Safari 13.1+
- ?? IE11 - Not supported (Clipboard API limitation)

## Notes

- The feature is non-destructive - original workflow remains unchanged
- Comments are only added during copy, not saved to the database
- Works with both light and dark themes
- Fully keyboard accessible
- No external dependencies required
