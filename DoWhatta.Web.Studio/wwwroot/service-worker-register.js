// PWA Service Worker Registration
window.blazorPWA = {
    installPromptEvent: null,
    isInstalled: false,

    // Initialize PWA functionality
    init: function () {
        // Check if already installed
        if (window.matchMedia('(display-mode: standalone)').matches || window.navigator.standalone === true) {
            this.isInstalled = true;
            console.log('[PWA] App is running in standalone mode');
        }

        // Register service worker
        if ('serviceWorker' in navigator) {
            navigator.serviceWorker.register('/service-worker.js', { scope: '/' })
                .then(registration => {
                    console.log('[PWA] Service Worker registered:', registration);

                    // Check for updates periodically
                    setInterval(() => {
                        registration.update();
                    }, 60000); // Check every minute
                })
                .catch(error => {
                    console.error('[PWA] Service Worker registration failed:', error);
                });
        }

        // Listen for beforeinstallprompt event
        window.addEventListener('beforeinstallprompt', (e) => {
            e.preventDefault();
            this.installPromptEvent = e;
            console.log('[PWA] Install prompt available');
            
            // Dispatch custom event to notify Blazor
            window.dispatchEvent(new CustomEvent('pwa-install-available'));
        });

        // Listen for app installed event
        window.addEventListener('appinstalled', () => {
            this.isInstalled = true;
            this.installPromptEvent = null;
            console.log('[PWA] App installed successfully');
            
            // Dispatch custom event to notify Blazor
            window.dispatchEvent(new CustomEvent('pwa-installed'));
        });
    },

    // Show install prompt
    showInstallPrompt: async function () {
        if (!this.installPromptEvent) {
            console.warn('[PWA] Install prompt not available');
            return { outcome: 'not-available' };
        }

        try {
            this.installPromptEvent.prompt();
            const result = await this.installPromptEvent.userChoice;
            
            if (result.outcome === 'accepted') {
                console.log('[PWA] User accepted install');
                this.installPromptEvent = null;
            } else {
                console.log('[PWA] User dismissed install');
            }
            
            return result;
        } catch (error) {
            console.error('[PWA] Install prompt error:', error);
            return { outcome: 'error', error: error.message };
        }
    },

    // Check if install prompt is available
    canInstall: function () {
        return this.installPromptEvent !== null;
    },

    // Check if app is installed
    isAppInstalled: function () {
        return this.isInstalled || 
               window.matchMedia('(display-mode: standalone)').matches || 
               window.navigator.standalone === true;
    },

    // Get display mode
    getDisplayMode: function () {
        if (window.navigator.standalone || window.matchMedia('(display-mode: standalone)').matches) {
            return 'standalone';
        }
        return 'browser';
    }
};

// Initialize on load
window.blazorPWA.init();
