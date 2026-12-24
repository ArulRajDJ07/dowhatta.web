// Device position for Higgs controls. Served as: _content/Higgs.Blazor/js/higgs-location.js
// Asks the browser once; the browser shows its own permission prompt. Nothing is sent anywhere from here.

export function getCurrentPosition() {
    return new Promise(resolve => {
        if (!navigator.geolocation) { resolve({ ok: false, error: "This device cannot tell where it is." }); return; }
        navigator.geolocation.getCurrentPosition(
            p => resolve({ ok: true, lat: p.coords.latitude, lng: p.coords.longitude, accuracy: p.coords.accuracy }),
            e => resolve({ ok: false, error: e.code === 1 ? "Location is turned off for this app. Allow it in your browser settings." : "Could not get your location. Try again." }),
            { enableHighAccuracy: true, timeout: 15000, maximumAge: 30000 });
    });
}
