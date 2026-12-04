# User Session Storage Architecture

## Overview
The Higgs.Blazor.Foundation library now supports user session storage for both **WebAssembly** and **Blazor Web/Server** hosting types. The implementation uses a common storage abstraction that automatically selects the appropriate storage mechanism based on the detected hosting type.

## Architecture

### Core Components

1. **IStorageProvider** - Common storage interface that abstracts storage operations
2. **WebAssemblyStorageProvider** - Implementation for WebAssembly using localStorage via JS Interop
3. **BlazorWebStorageProvider** - Implementation for Blazor Web/Server using in-memory scoped storage
4. **BrowserStorage** - Wrapper that uses IStorageProvider internally
5. **IBrowserService** - High-level service for user session and preference management
6. **HostingTypeDetector** - Service to detect the current hosting type

### Storage Providers

#### WebAssemblyStorageProvider
- **Hosting Type**: WebAssembly (client-side)
- **Storage Mechanism**: Browser localStorage via JS Interop
- **Lifetime**: Persists across browser sessions
- **Security**: Client-side storage (use with caution for sensitive data)

#### BlazorWebStorageProvider
- **Hosting Type**: Blazor Web/Server (server-side)
- **Storage Mechanism**: In-memory dictionary scoped per circuit
- **Lifetime**: Lasts for the duration of the SignalR circuit
- **Security**: Server-side storage (more secure for sensitive data)

### Automatic Detection

The storage provider is automatically selected during service registration based on the detected hosting type:

```csharp
// In ServiceExtensions.AddPlatformServices()
var isWebAssembly = System.Runtime.InteropServices.RuntimeInformation.OSDescription.Contains("Browser");

if (isWebAssembly)
{
    services.AddScoped<IStorageProvider, WebAssemblyStorageProvider>();
}
else
{
    services.AddScoped<IStorageProvider, BlazorWebStorageProvider>();
}
```

## Usage

### In Your Blazor Components

```csharp
@inject IBrowserService BrowserService

// Save user information after successful login
await BrowserService.SaveUserInfo(token, email, userData);

// Get user preference
var preference = await BrowserService.GetUserPreference();

// Save user preference
await BrowserService.SaveUserPreference(new UserPreference { IsDark = true });
```

### Service Registration

In your `Program.cs`:

```csharp
// Automatically registers the correct storage provider
builder.Services.AddPlatformServices(builder.Configuration);
```

## Key Features

1. **Transparent Switching**: Your code remains the same regardless of hosting type
2. **Type Safety**: Supports both string and generic type storage/retrieval
3. **Reusable**: Can be used across all products in the solution
4. **Extensible**: Easy to add new storage providers for other hosting scenarios

## Storage Keys

Defined in `AppSetting` class:
- `AppContext` - Stores the application context including user info and tokens
- `CurrentUser` - Stores the current user session
- `UserPreference` - Stores user preferences (theme, mobile mode, etc.)

## Important Considerations

### WebAssembly
- Data persists across sessions in localStorage
- Consider data size limits (~5-10MB)
- Data is accessible via browser dev tools

### Blazor Web/Server
- Data is scoped per SignalR circuit
- Data is lost when the circuit disconnects
- More secure as data stays on the server
- Consider implementing additional persistence if needed (database, distributed cache, etc.)

## Future Enhancements

For production scenarios with Blazor Web/Server, consider:
- Using ASP.NET Core Session with distributed cache (Redis, SQL Server)
- Implementing IDataProtector for sensitive data
- Adding persistence layer for critical user session data
