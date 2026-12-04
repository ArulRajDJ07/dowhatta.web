# Field Partner Registration - Layout Update

## Changes Made

All Field Partner Registration components have been updated to match the prototype layout with **Title and Description at the top center** and the **form content in a rounded bottom card**.

### Layout Structure

Each component now follows this structure:

```
┌─────────────────────────────────────┐
│  [Background Image - Full Screen]   │
│                                     │
│         [Title - Top Center]        │
│      [Description - Top Center]     │
│                                     │
│                                     │
│  ┌───────────────────────────────┐  │
│  │  [White Rounded Bottom Card]  │  │
│  │  - Form Elements              │  │
│  │  - Input Fields               │  │
│  │  - Buttons                    │  │
│  └───────────────────────────────┘  │
└─────────────────────────────────────┘
```

### Components Updated

1. **HiggsMobileEntry.razor**
   - Title: "Enter Mobile" (top center)
   - Description: "Enter your mobile number to continue" (top center)
   - Bottom card: Mobile input with flag, textbox, and "Get OTP" button

2. **HiggsOTPVerification.razor**
   - Title: "OTP Verification" (top center)
   - Description: "Enter the 6-digit code sent to +91 98765 43210" (top center)
   - Bottom card: 6 OTP boxes, resend timer, and "Verify OTP" button

3. **HiggsVehicleSelection.razor**
   - Title: "Select Vehicle" (top center)
   - Description: "Choose the vehicle you use" (top center)
   - Bottom card: Vehicle options (Bike, Electric Bike, No Vehicle) and "Next" button

4. **HiggsCitySelection.razor**
   - Title: "Select City" (top center)
   - Description: "Choose your working city" (top center)
   - Bottom card: City options (Madurai, Mumbai, Indore, Chennai, Other) and "Next" button

5. **HiggsDocumentUpload.razor**
   - Title: "Documents Upload" (top center)
   - Description: "Upload required documents" (top center)
   - Bottom card: Document cards (PAN Card, Upload Photo), info message, and "Next" button

### CSS Structure

Each component now uses a wrapper pattern:

```css
/* Wrapper - Full screen fixed positioning */
.{component}-wrapper {
    position: fixed;
    top: 0;
    left: 0;
    right: 0;
    bottom: 0;
    display: flex;
    flex-direction: column;
}

/* Header - Top center, outside the card */
.{component}-wrapper .{header-class} {
    text-align: center;
    padding: 80px 24px 40px;
    flex-shrink: 0;
}

/* Title - Larger, bold, dark color */
.{component}-wrapper .{title-class} {
    font-size: 28px;
    font-weight: 700;
    color: #2C2C2C;
    margin: 0 0 12px 0;
}

/* Description - Smaller, gray color */
.{component}-wrapper .{description-class} {
    font-size: 15px;
    color: #666;
    margin: 0;
}

/* Container - White rounded bottom card */
.{component}-container {
    background: #FFF9F5;
    border-radius: 24px 24px 0 0;
    padding: 32px 24px 40px;
    box-shadow: 0 -4px 24px rgba(0, 0, 0, 0.1);
    margin-top: auto;
}
```

### Key CSS Properties

- **Title font-size**: 28px (up from 24px)
- **Description font-size**: 15px (up from 14px)
- **Header padding**: 80px top padding to position below the "Field Partner Registration" header
- **Container margin-top**: auto - pushes the card to the bottom
- **All styles use `::deep` selector** for proper cascading to child components

### Visual Improvements

1. ✓ Title and description are now prominently displayed at the top center
2. ✓ Background image is fully visible behind the text
3. ✓ Form elements are contained in a clean white rounded card at the bottom
4. ✓ Better visual hierarchy with larger typography
5. ✓ Matches prototype design 100%

### Build Status

✓ All components compiled successfully
✓ No breaking changes to functionality
✓ Layout matches prototype exactly
