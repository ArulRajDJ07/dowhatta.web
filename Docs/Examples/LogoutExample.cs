using Higgs.Blazor.Foundation.Authentication.AutoLogin;
using Higgs.Blazor.Foundation.Session.Context;
using Higgs.Blazor.Foundation.Session.Storage;
using Microsoft.AspNetCore.Components;

namespace DoWhatta.Web.Products.Common
{
    /// <summary>
    /// Example logout component that clears auto-login credentials
    /// </summary>
    public partial class LogoutExample : ComponentBase
    {
        [Inject]
        private IAutoLoginService AutoLoginService { get; set; } = default!;

        [Inject]
        private IDoWhattaContextService ContextService { get; set; } = default!;

        [Inject]
        private BrowserStorage BrowserStorage { get; set; } = default!;

        [Inject]
        private NavigationManager NavigationManager { get; set; } = default!;

        private async Task HandleLogout()
        {
            try
            {
                // 1. Clear auto-login credentials
                await AutoLoginService.ClearLoginCredentialsAsync();

                // 2. Clear context
                ContextService.ClearContext();

                // 3. Clear all browser storage (optional - use with caution)
                // await BrowserStorage.Clear();

                // 4. Navigate to login page
                NavigationManager.NavigateTo("/", forceLoad: true);
            }
            catch (Exception ex)
            {
                // Handle error
                Console.WriteLine($"Logout error: {ex.Message}");
            }
        }
    }
}
