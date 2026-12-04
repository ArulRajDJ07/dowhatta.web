namespace Higgs.Blazor.Components.Feedback;

public enum HiggsLoaderType
{
    /// <summary>
    /// Inline loader - appears within the content flow
    /// </summary>
    Inline,
    
    /// <summary>
    /// Section loader - covers a specific section/container
    /// </summary>
    Section,
    
    /// <summary>
    /// Overlay loader - covers content with semi-transparent overlay
    /// </summary>
    Overlay,
    
    /// <summary>
    /// Full page loader - covers entire viewport
    /// </summary>
    FullPage
}

public enum HiggsLoaderSize
{
    Small,
    Medium,
    Large,
    ExtraLarge
}

public enum HiggsLoaderTheme
{
    /// <summary>
    /// Light theme - default theme with light background
    /// </summary>
    Light,
    
    /// <summary>
    /// Dark theme - dark background and light text
    /// </summary>
    Dark
}
