namespace Higgs.Blazor.Components.Platform.Builder
{
    /// <summary>
    /// Defines the rendering mode for HiggsFormBuilder component.
    /// </summary>
    public enum FormBuilderRenderMode
    {
        /// <summary>
        /// Mobile theme rendering (Sticky theme for Konnet/StoreWings apps).
        /// Uses input-style classes with borders and icons.
        /// </summary>
        Mobile,

        /// <summary>
        /// Web theme rendering (Nowa theme for Studio).
        /// Uses standard Bootstrap form-control classes.
        /// </summary>
        Web
    }
}
