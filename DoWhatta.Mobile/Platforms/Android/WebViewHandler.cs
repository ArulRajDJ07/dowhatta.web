using Android.Webkit;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace DoWhatta.Mobile.Platforms.Android
{
    public class CustomWebViewHandler : WebViewHandler
    {
        protected override void ConnectHandler(global::Android.Webkit.WebView platformView)
        {
            base.ConnectHandler(platformView);
            
            // Enable JavaScript
            platformView.Settings.JavaScriptEnabled = true;
            
            // Enable DOM storage
            platformView.Settings.DomStorageEnabled = true;
            
            // Enable mixed content (HTTP and HTTPS)
            platformView.Settings.MixedContentMode = MixedContentHandling.AlwaysAllow;

            // Set user agent string
            platformView.Settings.UserAgentString = WebSettings.GetDefaultUserAgent(platformView.Context);

            // Enable zoom controls
            platformView.Settings.SetSupportZoom(true);
            platformView.Settings.BuiltInZoomControls = true;
            platformView.Settings.DisplayZoomControls = false;
            
            // Enable caching
            platformView.Settings.CacheMode = CacheModes.Default;
            
            // Set a WebViewClient to handle page loading
            platformView.SetWebViewClient(new CustomWebViewClient());
        }
    }
    
    public class CustomWebViewClient : WebViewClient
    {
        public override void OnReceivedError(global::Android.Webkit.WebView view, IWebResourceRequest request, WebResourceError error)
        {
            base.OnReceivedError(view, request, error);
            System.Diagnostics.Debug.WriteLine($"WebView Error: {error.Description}");
        }

        public override void OnReceivedHttpError(global::Android.Webkit.WebView view, IWebResourceRequest request, WebResourceResponse errorResponse)
        {
            base.OnReceivedHttpError(view, request, errorResponse);
            System.Diagnostics.Debug.WriteLine($"WebView HTTP Error: {errorResponse.StatusCode}");
        }

        public override void OnPageFinished(global::Android.Webkit.WebView view, string url)
        {
            base.OnPageFinished(view, url);
            System.Diagnostics.Debug.WriteLine($"WebView Page Finished: {url}");
        }
    }
}
