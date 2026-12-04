# Auto-Login Feature

## Overview
The auto-login feature enables users to remain logged in to the PWA application across sessions, eliminating the need to re-enter credentials every time they open the app. This is particularly useful for Progressive Web Apps (PWA) where users expect a native app-like experience.

## How It Works

### 1. **Configuration**
Auto-login is controlled via the `ProductSettings` configuration in `appsettings.json`:

```json
"ProductSettings": {
  "EnableAutoLogin": true
}
```

### 2. **Login Flow**
When a user successfully logs in:
1. The authentication token and refresh token are obtained from the server
2. User credentials are saved to browser storage (localStorage for WebAssembly, ProtectedSessionStorage for Server)
3. The `AutoLoginService` stores:
   - User email
   - Access token
   - Refresh token (if available)
   - Tenant information

### 3. **Auto-Login on App Startup**
When the app loads (`App.razor.cs` - `OnAfterRenderAsync`):
1. Checks if `EnableAutoLogin` is enabled in configuration
2. Verifies if the user is not already authenticated
3. Attempts to retrieve saved credentials from storage
4. If refresh token exists, attempts to refresh the access token
5. If successful, sets up the user context and navigates to home page

### 4. **Token Refresh**
- If a refresh token is available, the system attempts to refresh the access token
- This ensures the user stays logged in even if the access token has expired
- If refresh fails, saved credentials are cleared and user must log in again

## Security Considerations

1. **Storage**: Credentials are stored in browser storage:
   - **WebAssembly**: Uses `localStorage` (persists across browser sessions)
   - **Blazor Server**: Uses `ProtectedSessionStorage` (encrypted, session-scoped)

2. **Token Management**: 
   - Access tokens and refresh tokens are stored securely
   - Tokens are automatically refreshed when possible
   - Failed authentications clear stored credentials

3. **Configuration Control**: 
   - Can be disabled per product variant
   - Centrally managed through `appsettings.json`

## Usage

### Enable Auto-Login for a Product
In `appsettings.json`:
```json
"ProductSettings": {
  "ProductVariant": "Studio",
  "EnableAutoLogin": true
}
```

### Disable Auto-Login for a Product
```json
"ProductSettings": {
  "ProductVariant": "Studio",
  "EnableAutoLogin": false
}
```

### Clear Auto-Login Credentials
To clear saved credentials (e.g., on logout):
```csharp
await AutoLoginService.ClearLoginCredentialsAsync();
```

### Check if Credentials are Saved
```csharp
var hasCredentials = await AutoLoginService.HasSavedCredentialsAsync();
```

## Implementation Details

### Key Components

1. **`IAutoLoginService`** / **`AutoLoginService`**
   - Manages saving and retrieving login credentials
   - Handles token refresh logic
   - Provides credential clearing functionality

2. **`App.razor.cs`**
   - Implements auto-login on app startup
   - Checks configuration and user state
   - Handles navigation after successful auto-login

3. **`Login.razor.cs`**
   - Saves credentials after successful login
   - Integrated into existing login flow

4. **`ProductSettings`**
   - Configuration model with `EnableAutoLogin` property
   - Allows per-product control of auto-login

## Product Variants Supported

- ✅ **Studio** - Full auto-login support
- ✅ **KonnectIN** - Full auto-login support  
- ⚠️ **StoreWings** - Can be enabled by updating login flow
- ⚠️ **Joshbrains** - Can be enabled by updating login flow

## Testing

### Test Auto-Login
1. Enable `EnableAutoLogin` in `appsettings.json`
2. Log in to the application
3. Close the browser/tab
4. Reopen the application
5. ✅ Should automatically navigate to home page without login prompt

### Test Auto-Login Disabled
1. Disable `EnableAutoLogin` in `appsettings.json`
2. Log in to the application
3. Close the browser/tab
4. Reopen the application
5. ✅ Should show login page

### Test Token Refresh
1. Log in and let the access token expire (or manually set a short expiry)
2. Reopen the application
3. ✅ Should automatically refresh the token and log in

## Troubleshooting

### Auto-Login Not Working
1. Check `EnableAutoLogin` is set to `true` in `appsettings.json`
2. Verify browser storage is not disabled
3. Check browser console for any JavaScript errors
4. Ensure tokens are being saved (check browser DevTools > Application > Storage)

### Infinite Login Loop
1. Check that token refresh is working correctly
2. Verify API endpoints are accessible
3. Clear browser storage and try again

### Credentials Not Persisting
1. For WebAssembly: Check that localStorage is enabled
2. For Blazor Server: Verify ProtectedSessionStorage is working
3. Check that `BrowserStorage` is correctly configured

## Future Enhancements

- [ ] Add "Remember Me" checkbox option for user control
- [ ] Implement biometric authentication (fingerprint/face recognition) for PWA
- [ ] Add auto-logout after specified inactivity period
- [ ] Support multiple account switching
- [ ] Add encrypted credential storage option

## Related Files

- `Higgs.Blazor.Foundation/Authentication/AutoLogin/IAutoLoginService.cs`
- `Higgs.Blazor.Foundation/Authentication/AutoLogin/AutoLoginService.cs`
- `DoWhatta.Web.Platform/Service/Extension/Settings/DoWhattaAPISetting.cs`
- `DoWhatta.Web.Studio/Components/App.razor.cs`
- `Products/Studio/DoWhatta.Web.Products.Studio/Pages/Features/User/Login.razor.cs`
- `Products/KonnectIN/DoWhatta.Web.Products.KonnetIN/Pages/Features/User/Login.razor.cs`
