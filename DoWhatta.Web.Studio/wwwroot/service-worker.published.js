// Caution! Be sure you understand the caching strategy before making changes.
// See https://bit.ly/blazor-service-worker for details.

const CACHE_NAME = 'dowhatta-studio-cache-v3';
const OFFLINE_CACHE_NAME = 'dowhatta-studio-offline-cache-v3';

// Files to cache for offline support
const offlineAssets = [
    '/',
    '/offline.html',
    '/manifest.json',
    '/_content/Higgs.Blazor.Theme/img/theappstars-favicon.png',
    '/favicon.ico',
    '/pwa-install.css'
];

self.addEventListener('install', event => {
    console.log('[Service Worker] Installing...');
    event.waitUntil(
        caches.open(OFFLINE_CACHE_NAME)
            .then(cache => {
                console.log('[Service Worker] Caching offline assets');
                return cache.addAll(offlineAssets.map(url => new Request(url, { cache: 'no-cache' })))
                    .catch(error => {
                        console.error('[Service Worker] Cache add failed:', error);
                        // Continue anyway - some assets might be cached
                    });
            })
            .catch(error => {
                console.error('[Service Worker] Cache installation failed:', error);
            })
    );
    self.skipWaiting();
});

self.addEventListener('activate', event => {
    console.log('[Service Worker] Activating...');
    event.waitUntil(
        caches.keys().then(cacheNames => {
            return Promise.all(
                cacheNames.map(cacheName => {
                    if (cacheName !== CACHE_NAME && cacheName !== OFFLINE_CACHE_NAME) {
                        console.log('[Service Worker] Deleting old cache:', cacheName);
                        return caches.delete(cacheName);
                    }
                })
            );
        })
    );
    return self.clients.claim();
});

self.addEventListener('fetch', event => {
    // Network-first strategy for API calls
    if (event.request.url.includes('/api/') || event.request.url.includes('azurewebsites.net')) {
        event.respondWith(
            fetch(event.request)
                .catch(() => {
                    return new Response(
                        JSON.stringify({ error: 'Network unavailable' }),
                        { headers: { 'Content-Type': 'application/json' } }
                    );
                })
        );
        return;
    }

    // Cache-first strategy for static assets
    event.respondWith(
        caches.match(event.request)
            .then(response => {
                if (response) {
                    return response;
                }

                return fetch(event.request)
                    .then(response => {
                        // Don't cache non-successful responses
                        if (!response || response.status !== 200 || response.type !== 'basic') {
                            return response;
                        }

                        // Clone the response
                        const responseToCache = response.clone();

                        caches.open(CACHE_NAME)
                            .then(cache => {
                                cache.put(event.request, responseToCache);
                            });

                        return response;
                    })
                    .catch(() => {
                        // Return offline page for navigation requests
                        if (event.request.mode === 'navigate') {
                            return caches.match('/offline.html');
                        }
                        return null;
                    });
            })
    );
});

// Listen for messages from the client
self.addEventListener('message', event => {
    if (event.data && event.data.type === 'SKIP_WAITING') {
        self.skipWaiting();
    }
});
