using Microsoft.AspNetCore.Components;
using DoWhatta.Web.Platform.Service.Settings;
using Higgs.Blazor.Foundation.Session.Context;

namespace DoWhatta.Web.Studio.Components
{
    public partial class App
    {
        [Inject]
        private ProductSettings ProductSettings { get; set; } = default!;

        [Inject]
        private IDoWhattaContextService ContextService { get; set; } = default!;

        /// <summary>Running product (theme colour and icon for the page head).</summary>
        [Inject]
        private DoWhatta.Web.Studio.Modules.ProductModule ProductModule { get; set; } = default!;

        public string PageTitle => ProductSettings?.Title ?? "AppStars Platform";
        public string PageDescription => ProductSettings?.Description ?? "Appstar | Zero-Code Platform - Experience the simplicity of no-code with the power of low-code to embark on an enterprise-wide digital transformation journey.";

        protected override async Task OnInitializedAsync()
        {
            // Skip initialization during prerendering
            // ProtectedSessionStorage can only be accessed after the circuit is established
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                // Initialize context after the first render when the circuit is established
                await ContextService.InitializeAsync();
                StateHasChanged(); // Refresh the UI if context was loaded
            }
        }
    }
}
