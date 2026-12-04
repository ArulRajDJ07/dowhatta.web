// Blazor Server PWA Service Worker (Development Mode)
// In development, we use a simple pass-through to allow hot reload

self.addEventListener('install', event => {
    console.log('[Service Worker] Installing...');
    self.skipWaiting();
});

self.addEventListener('activate', event => {
    console.log('[Service Worker] Activating...');
    event.waitUntil(self.clients.claim());
});

// In development, always fetch from the network (no caching)
// This ensures changes are immediately visible during development
self.addEventListener('fetch', event => {
    // Let all requests pass through to the network
    event.respondWith(fetch(event.request));
});

