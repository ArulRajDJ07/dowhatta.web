// HiggsMap — Leaflet.js interop module
// Part of the Higgs Blazor Component Library
// Served as: _content/Higgs.Blazor/js/higgs-map.js

const _instances = {};

// ─── Public API ────────────────────────────────────────────────────────────────

/**
 * Initialise a Leaflet map.
 * @param {string} elementId  - id of the host <div>
 * @param {number} lat        - centre latitude
 * @param {number} lng        - centre longitude
 * @param {number} zoom       - initial zoom level
 * @param {string} tileUrl    - tile layer URL template (pass empty string for default OSM)
 * @param {Array}  markers    - array of { lat, lng, title, subtitle, color }
 * @param {boolean} interactive - whether the user can pan/zoom
 * @param {string} attribution - HTML credit for the tile provider (shown bottom-right)
 * @param {number} maxZoom    - highest zoom the provider serves
 */
export function initMap(elementId, lat, lng, zoom, tileUrl, markers, interactive, attribution, maxZoom) {
    destroyMap(elementId);

    const el = document.getElementById(elementId);
    if (!el) return;

    const map = L.map(elementId, {
        zoomControl:       false,
        attributionControl: true,
        dragging:          interactive,
        scrollWheelZoom:   false,
        doubleClickZoom:   false,
        touchZoom:         interactive,
        keyboard:          false,
    }).setView([lat, lng], zoom);

    // Tile layer — the provider comes from the host (HiggsMapTileProvider); OpenStreetMap when none is given.
    const tiles = tileUrl && tileUrl.length > 0
        ? tileUrl
        : 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';

    L.tileLayer(tiles, {
        attribution: attribution || '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
        maxZoom: maxZoom || 19,
    }).addTo(map);

    _instances[elementId] = map;

    if (markers && markers.length > 0) {
        _addMarkers(elementId, markers);
    }

    // Force Leaflet to recalculate container size after Blazor layout settles
    setTimeout(() => {
        if (_instances[elementId]) {
            _instances[elementId].invalidateSize();
        }
    }, 150);
}

/**
 * Replace all markers on the map without recreating it.
 */
export function updateMarkers(elementId, markers) {
    const map = _instances[elementId];
    if (!map) return;

    map.eachLayer(layer => {
        if (layer instanceof L.Marker) map.removeLayer(layer);
    });

    _addMarkers(elementId, markers);
}

/**
 * Smoothly pan & zoom the map centre.
 */
export function panTo(elementId, lat, lng, zoom) {
    const map = _instances[elementId];
    if (!map) return;
    map.setView([lat, lng], zoom ?? map.getZoom(), { animate: true });
}

/**
 * Destroy a map instance (called from IAsyncDisposable).
 */
export function destroyMap(elementId) {
    if (_instances[elementId]) {
        _instances[elementId].remove();
        delete _instances[elementId];
    }
}

// ─── Internal helpers ──────────────────────────────────────────────────────────

function _addMarkers(elementId, markers) {
    const map = _instances[elementId];
    if (!map) return;

    markers.forEach(m => {
        const marker = L.marker([m.lat, m.lng], { icon: _buildIcon(m.color ?? '#E63946') })
            .addTo(map);

        if (m.title) {
            marker.bindPopup(
                `<strong style="font-size:13px">${m.title}</strong>${m.subtitle ? `<br/><span style="font-size:12px;color:#555">${m.subtitle}</span>` : ''}`,
                { closeButton: false, className: 'higgs-map-popup' }
            );
        }
    });
}

function _buildIcon(color) {
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="30" height="40" viewBox="0 0 30 40">
        <path d="M15 0C6.716 0 0 6.716 0 15c0 10.313 15 25 15 25S30 25.313 30 15C30 6.716 23.284 0 15 0z" fill="${color}"/>
        <circle cx="15" cy="15" r="6.5" fill="white"/>
    </svg>`;

    return L.divIcon({
        html:        svg,
        iconSize:    [30, 40],
        iconAnchor:  [15, 40],
        popupAnchor: [0, -42],
        className:   'higgs-map-icon',
    });
}
