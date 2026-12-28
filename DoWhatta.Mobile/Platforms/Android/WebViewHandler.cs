using Android.Webkit;
using Microsoft.Maui.Handlers;

namespace DoWhatta.Mobile.Platforms.Android
{
    /// <summary>
    /// Settings the site needs inside the Android web view. MAUI's own WebViewClient is kept
    /// (it raises Navigating/Navigated, which the Back button and the offline screen rely on).
    /// </summary>
    public class CustomWebViewHandler : WebViewHandler
    {
        protected override void ConnectHandler(global::Android.Webkit.WebView platformView)
        {
            base.ConnectHandler(platformView);

            var settings = platformView.Settings;
            settings.JavaScriptEnabled = true;
            settings.DomStorageEnabled = true;       // localStorage, so the site can keep its sign-in
            settings.MediaPlaybackRequiresUserGesture = false;
            settings.AllowFileAccess = false;
            settings.AllowContentAccess = true;      // lets the file picker hand back content:// files
            settings.SetSupportZoom(false);
            settings.CacheMode = CacheModes.Default;

            var cookies = CookieManager.Instance;
            cookies?.SetAcceptCookie(true);
            cookies?.SetAcceptThirdPartyCookies(platformView, true);

            // Photo/document upload, camera, microphone and location requests from the site.
            platformView.SetWebChromeClient(new SiteChromeClient(this));
        }
    }
}
