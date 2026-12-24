namespace Higgs.Blazor.Components.Platform.Mobile
{
    /// <summary>
    /// Where a <see cref="HiggsMap"/> gets its background tiles. Register one in the host's services
    /// (<c>services.AddSingleton(new HiggsMapTileProvider { ... })</c>) to switch every map in the app to another
    /// provider with no code change in any product. Without one, maps use <see cref="OpenStreetMap"/>.
    /// </summary>
    public sealed class HiggsMapTileProvider
    {
        /// <summary>Tile URL template, e.g. <c>https://{s}.tile.example.com/{z}/{x}/{y}.png</c>. Put any key in the URL.</summary>
        public string UrlTemplate { get; init; } = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";

        /// <summary>HTML shown in the map's bottom-right corner. Most providers require it; keep it visible.</summary>
        public string Attribution { get; init; } = "&copy; <a href=\"https://www.openstreetmap.org/copyright\">OpenStreetMap</a> contributors";

        public int MaxZoom { get; init; } = 19;

        /// <summary>
        /// The default: tile.openstreetmap.org. Free and needs no account, but it is a volunteer-run service for light use
        /// with no uptime promise (see https://operations.osmfoundation.org/policies/tiles/). Use a hosted or self-run tile
        /// server for production traffic.
        /// </summary>
        public static HiggsMapTileProvider OpenStreetMap { get; } = new();
    }
}
