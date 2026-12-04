namespace Higgs.Blazor.Components.Platform.Mobile;

/// <summary>
/// Represents a location pin on a <see cref="HiggsMap"/>.
/// </summary>
public class HiggsMapMarker
{
    /// <summary>Pin latitude.</summary>
    public double Latitude { get; set; }

    /// <summary>Pin longitude.</summary>
    public double Longitude { get; set; }

    /// <summary>Bold heading shown in the popup when the pin is tapped.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Secondary line shown below <see cref="Title"/> in the popup.</summary>
    public string Subtitle { get; set; } = string.Empty;

    /// <summary>
    /// CSS colour string for the pin (default: Higgs red <c>#E63946</c>).
    /// </summary>
    public string Color { get; set; } = "#E63946";

    /// <summary>Optional short label — reserved for future use.</summary>
    public string Label { get; set; } = string.Empty;
}
