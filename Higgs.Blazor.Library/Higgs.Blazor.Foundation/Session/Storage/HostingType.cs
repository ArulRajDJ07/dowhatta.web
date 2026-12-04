namespace Higgs.Blazor.Foundation.Session.Storage
{
    /// <summary>
    /// Represents the hosting type of the Blazor application
    /// </summary>
    public enum HostingType
    {
        /// <summary>
        /// WebAssembly client-side hosting
        /// </summary>
        WebAssembly,

        /// <summary>
        /// Blazor Server or Blazor Web App with Interactive Server
        /// </summary>
        BlazorWeb
    }
}
