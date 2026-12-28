using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using AndroidX.Core.View;

namespace DoWhatta.Mobile
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            if (Window is not null)
            {
                // Draw edge-to-edge (mandatory on Android 15+) with transparent system bars.
                WindowCompat.SetDecorFitsSystemWindows(Window, false);
                Window.SetStatusBarColor(Android.Graphics.Color.Transparent);
                Window.SetNavigationBarColor(Android.Graphics.Color.Transparent);

                // Dark status-bar icons (clock/battery) for a light/white header.
                var insetsController = WindowCompat.GetInsetsController(Window, Window.DecorView);
                if (insetsController is not null)
                {
                    insetsController.AppearanceLightStatusBars = true;
                    insetsController.AppearanceLightNavigationBars = true;
                }

                // env(safe-area-inset-*) is unreliable inside the Android WebView, so
                // read the real system-bar insets and apply them as padding to the
                // content view. This pushes the WebView below the status bar and above
                // the gesture navigation bar, like standard native apps.
                var content = FindViewById(Android.Resource.Id.Content);
                if (content is not null)
                {
                    content.SetBackgroundColor(Android.Graphics.Color.White);
                    ViewCompat.SetOnApplyWindowInsetsListener(content, new SystemBarsInsetsListener());
                }
            }
        }

        protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
        {
            base.OnActivityResult(requestCode, resultCode, data);
            DoWhatta.Mobile.Platforms.Android.SiteChromeClient.HandleActivityResult(requestCode, resultCode, data);
        }

        protected override void OnPause()
        {
            // Write cookies to disk so the sign-in survives the app being closed.
            Android.Webkit.CookieManager.Instance?.Flush();
            base.OnPause();
        }

        private sealed class SystemBarsInsetsListener : Java.Lang.Object, IOnApplyWindowInsetsListener
        {
            public WindowInsetsCompat OnApplyWindowInsets(Android.Views.View? v, WindowInsetsCompat? insets)
            {
                if (v is null || insets is null)
                {
                    return insets ?? WindowInsetsCompat.Consumed;
                }

                var bars = insets.GetInsets(WindowInsetsCompat.Type.SystemBars());
                v.SetPadding(bars.Left, bars.Top, bars.Right, bars.Bottom);
                return insets;
            }
        }
    }
}
