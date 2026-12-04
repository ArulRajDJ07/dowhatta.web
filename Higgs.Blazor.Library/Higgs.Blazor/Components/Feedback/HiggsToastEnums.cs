namespace Higgs.Blazor.Components.Feedback;

/// <summary>
/// Defines the type of toast notification.
/// </summary>
public enum HiggsToastType
{
    /// <summary>
    /// Success notification with green color scheme.
    /// </summary>
    Success,

    /// <summary>
    /// Error notification with red color scheme.
    /// </summary>
    Error,

    /// <summary>
    /// Warning notification with orange/yellow color scheme.
    /// </summary>
    Warning,

    /// <summary>
    /// Informational notification with blue color scheme.
    /// </summary>
    Info
}

/// <summary>
/// Defines the position of the toast notification on the screen.
/// </summary>
public enum HiggsToastPosition
{
    /// <summary>
    /// Top-right corner of the screen.
    /// </summary>
    TopRight,

    /// <summary>
    /// Top-left corner of the screen.
    /// </summary>
    TopLeft,

    /// <summary>
    /// Top-center of the screen.
    /// </summary>
    TopCenter,

    /// <summary>
    /// Bottom-right corner of the screen.
    /// </summary>
    BottomRight,

    /// <summary>
    /// Bottom-left corner of the screen.
    /// </summary>
    BottomLeft,

    /// <summary>
    /// Bottom-center of the screen.
    /// </summary>
    BottomCenter
}
