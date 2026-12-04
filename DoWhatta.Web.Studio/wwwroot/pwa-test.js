/* PWA TEST SCRIPT
 * Copy and paste this into your browser console to test PWA functionality
 */

console.log('=== PWA DIAGNOSTIC TOOL ===\n');

// Test 1: Check if service worker API is available
console.log('1. Service Worker API Available:', 'serviceWorker' in navigator ? '✅ YES' : '❌ NO');

// Test 2: Check registered service workers
if ('serviceWorker' in navigator) {
    navigator.serviceWorker.getRegistrations().then(registrations => {
        console.log('2. Registered Service Workers:', registrations.length);
        registrations.forEach((reg, index) => {
            console.log(`   SW ${index + 1}:`, reg.active?.scriptURL || 'Not activated');
            console.log('   State:', reg.active?.state || 'N/A');
        });
    });
} else {
    console.log('2. Service Workers: Not supported');
}

// Test 3: Check PWA helper functions
console.log('3. PWA Helper Available:', typeof window.blazorPWA !== 'undefined' ? '✅ YES' : '❌ NO');

if (typeof window.blazorPWA !== 'undefined') {
    console.log('   Can Install:', window.blazorPWA.canInstall() ? '✅ YES' : '❌ NO');
    console.log('   Is Installed:', window.blazorPWA.isAppInstalled() ? '✅ YES' : '❌ NO');
    console.log('   Display Mode:', window.blazorPWA.getDisplayMode());
} else {
    console.log('   ⚠️ blazorPWA not loaded - check if service-worker-register.js loaded');
}

// Test 4: Check manifest
fetch('/manifest.json')
    .then(response => response.json())
    .then(manifest => {
        console.log('4. Manifest.json:', '✅ LOADED');
        console.log('   App Name:', manifest.name);
        console.log('   Short Name:', manifest.short_name);
        console.log('   Icons:', manifest.icons?.length || 0, 'defined');
    })
    .catch(error => {
        console.log('4. Manifest.json:', '❌ FAILED', error.message);
    });

// Test 5: Check if icons are accessible
const iconTests = [
    '/icon-192.svg',
    '/icon-512.svg',
    '/favicon.ico'
];

console.log('5. Icon Accessibility:');
iconTests.forEach(icon => {
    fetch(icon)
        .then(response => {
            if (response.ok) {
                console.log(`   ${icon}:`, '✅ OK');
            } else {
                console.log(`   ${icon}:`, '❌ FAILED', response.status);
            }
        })
        .catch(error => {
            console.log(`   ${icon}:`, '❌ ERROR', error.message);
        });
});

// Test 6: Check HTTPS
console.log('6. Protocol:', window.location.protocol === 'https:' ? '✅ HTTPS' : 
                            window.location.hostname === 'localhost' ? '✅ Localhost (OK)' : 
                            '⚠️ HTTP (PWA requires HTTPS in production)');

// Test 7: Check display mode
console.log('7. Display Mode:', 
    window.matchMedia('(display-mode: standalone)').matches ? '✅ Standalone (Installed)' :
    window.navigator.standalone ? '✅ Standalone (iOS)' :
    '🌐 Browser Mode');

// Test 8: Manual install trigger
console.log('\n=== MANUAL ACTIONS ===');
console.log('To manually trigger install prompt, run:');
console.log('  window.blazorPWA.showInstallPrompt()');
console.log('\nTo check install status again, run:');
console.log('  window.blazorPWA.canInstall()');

// Test 9: Event listeners
console.log('\n=== EVENT LISTENERS ===');
console.log('Listening for PWA events...');

window.addEventListener('beforeinstallprompt', (e) => {
    console.log('🎉 INSTALL PROMPT AVAILABLE!');
    console.log('   Browser is ready to show install dialog');
    console.log('   Run: window.blazorPWA.showInstallPrompt()');
});

window.addEventListener('appinstalled', () => {
    console.log('🎉 APP INSTALLED SUCCESSFULLY!');
});

// Test 10: Cache status
caches.keys().then(cacheNames => {
    console.log('\n=== CACHE STATUS ===');
    console.log('Cached storage keys:', cacheNames.length ? cacheNames : 'None');
});

console.log('\n=== END DIAGNOSTIC ===');
console.log('💡 TIP: If install icon not visible, wait 30 seconds or navigate to another page');
