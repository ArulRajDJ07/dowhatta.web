using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Platform.Mobile
{
    /// <summary>
    /// A Higgs map control powered by Leaflet.js and OpenStreetMap.
    /// Renders an interactive pin map inside any Higgs layout.
    /// </summary>
    public partial class HiggsMap : HiggsComponent, IAsyncDisposable
    {
        // ── Injected services ────────────────────────────────────────────────────

        [Inject] private IJSRuntime JS { get; set; } = default!;
        [Inject] private IServiceProvider Services { get; set; } = default!;

        // ── Parameters ───────────────────────────────────────────────────────────

        /// <summary>
        /// Height of the map (CSS value). Default: <c>200px</c>.
        /// </summary>
        [Parameter] public string Height { get; set; } = "200px";

        /// <summary>
        /// Border-radius applied to the map wrapper (CSS value). Default: <c>0px</c>.
        /// Override via the <c>--higgs-map-radius</c> CSS variable or this parameter.
        /// </summary>
        [Parameter] public string BorderRadius { get; set; } = "0px";

        /// <summary>Centre latitude. Default: Bengaluru.</summary>
        [Parameter] public double Latitude { get; set; } = 12.9716;

        /// <summary>Centre longitude. Default: Bengaluru.</summary>
        [Parameter] public double Longitude { get; set; } = 77.5946;

        /// <summary>Initial zoom level (1–19). Default: <c>14</c>.</summary>
        [Parameter] public int Zoom { get; set; } = 14;

        /// <summary>
        /// Whether the user can pan and zoom the map. Default: <c>true</c>.
        /// Set to <c>false</c> for a static preview map.
        /// </summary>
        [Parameter] public bool Interactive { get; set; } = true;

        /// <summary>
        /// Optional tile server URL template for this map only. Leave empty to use <see cref="Provider"/>, else the
        /// <see cref="HiggsMapTileProvider"/> registered in the host's services, else OpenStreetMap.
        /// </summary>
        [Parameter] public string TileUrl { get; set; } = string.Empty;

        /// <summary>Tile provider for this map. Normally left unset so that every map follows the host's registration.</summary>
        [Parameter] public HiggsMapTileProvider? Provider { get; set; }

        /// <summary>Collection of pins to display on the map.</summary>
        [Parameter] public List<HiggsMapMarker> Markers { get; set; } = new();

        /// <summary>
        /// Raised when a marker pin is clicked (passes the clicked <see cref="HiggsMapMarker"/>).
        /// </summary>
        [Parameter] public EventCallback<HiggsMapMarker> OnMarkerClick { get; set; }

        // ── State ────────────────────────────────────────────────────────────────

        private readonly string _mapId = $"higgs-map-{Guid.NewGuid():N}";
        private IJSObjectReference? _module;
        private bool _initialised;

        // ── Lifecycle ────────────────────────────────────────────────────────────

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender || !Visible) return;

            await EnsureLeafletLoadedAsync();

            _module = await JS.InvokeAsync<IJSObjectReference>(
                "import", "./_content/theappstars.Higgs/js/higgs-map.js");

            var markerPayload = BuildMarkerPayload(Markers);
            var provider = Provider
                ?? Services.GetService(typeof(HiggsMapTileProvider)) as HiggsMapTileProvider
                ?? HiggsMapTileProvider.OpenStreetMap;
            var tiles = string.IsNullOrWhiteSpace(TileUrl) ? provider.UrlTemplate : TileUrl;

            await _module.InvokeVoidAsync(
                "initMap",
                _mapId, Latitude, Longitude, Zoom, tiles, markerPayload, Interactive, provider.Attribution, provider.MaxZoom);

            _initialised = true;
        }

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>
        /// Replaces all markers on the map at runtime without recreating the map.
        /// </summary>
        public async Task UpdateMarkersAsync(List<HiggsMapMarker> markers)
        {
            if (_module is null || !_initialised) return;
            Markers = markers;
            await _module.InvokeVoidAsync("updateMarkers", _mapId, BuildMarkerPayload(markers));
        }

        /// <summary>
        /// Smoothly pans and zooms the map to the specified coordinates.
        /// </summary>
        public async Task PanToAsync(double lat, double lng, int? zoom = null)
        {
            if (_module is null || !_initialised) return;
            await _module.InvokeVoidAsync("panTo", _mapId, lat, lng, zoom);
        }

        // ── IAsyncDisposable ─────────────────────────────────────────────────────

        public async ValueTask DisposeAsync()
        {
            if (_module is not null)
            {
                if (_initialised)
                    await _module.InvokeVoidAsync("destroyMap", _mapId);

                await _module.DisposeAsync();
            }
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        private static IEnumerable<object> BuildMarkerPayload(IEnumerable<HiggsMapMarker> markers) =>
            markers.Select(m => new
            {
                lat      = m.Latitude,
                lng      = m.Longitude,
                title    = m.Title,
                subtitle = m.Subtitle,
                color    = m.Color,
            });

        /// <summary>
        /// Lazily injects the Leaflet CSS and JS from CDN into the document head,
        /// then waits until <c>window.L</c> is ready.
        /// </summary>
        private async Task EnsureLeafletLoadedAsync()
        {
            // Inject CSS (idempotent)
            await JS.InvokeVoidAsync("eval", @"
(function(){
    if (document.getElementById('higgs-leaflet-css')) return;
    var l = document.createElement('link');
    l.id = 'higgs-leaflet-css';
    l.rel = 'stylesheet';
    l.href = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.css';
    l.crossOrigin = '';
    document.head.appendChild(l);
})();");

            // Inject JS (idempotent)
            await JS.InvokeVoidAsync("eval", @"
(function(){
    if (window.L || document.getElementById('higgs-leaflet-js')) return;
    var s = document.createElement('script');
    s.id = 'higgs-leaflet-js';
    s.src = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.js';
    s.crossOrigin = '';
    document.head.appendChild(s);
})();");

            // Poll until Leaflet is ready (max 3 s)
            for (int i = 0; i < 30; i++)
            {
                bool ready = await JS.InvokeAsync<bool>("eval", "typeof window.L !== 'undefined'");
                if (ready) break;
                await Task.Delay(100);
            }
        }
    }
}
