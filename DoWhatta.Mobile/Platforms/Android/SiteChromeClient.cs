using Android.App;
using Android.Content;
using Android.Net;
using Android.OS;
using Android.Provider;
using Android.Webkit;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using AndroidUri = Android.Net.Uri;

namespace DoWhatta.Mobile.Platforms.Android
{
    /// <summary>
    /// Handles what the site asks of the phone: choosing or taking a photo/document for an
    /// &lt;input type="file"&gt;, camera and microphone, and location. Only the app's own site is allowed.
    /// </summary>
    public sealed class SiteChromeClient : MauiWebChromeClient
    {
        public const int FileChooserRequestCode = 0x4B30;

        private static IValueCallback? pendingCallback;
        private static AndroidUri? pendingCameraUri;

        public SiteChromeClient(IWebViewHandler handler) : base(handler)
        {
        }

        // ---- File / photo / document upload -------------------------------------------------

        public override bool OnShowFileChooser(global::Android.Webkit.WebView? webView, IValueCallback? filePathCallback,
            FileChooserParams? fileChooserParams)
        {
            var activity = Platform.CurrentActivity;
            if (activity is null || filePathCallback is null)
            {
                return false;
            }

            // A new request cancels an unfinished earlier one so the page's input is never left hanging.
            pendingCallback?.OnReceiveValue(null);
            pendingCallback = filePathCallback;
            pendingCameraUri = null;

            _ = StartChooserAsync(activity, fileChooserParams);
            return true;
        }

        private static async Task StartChooserAsync(Activity activity, FileChooserParams? chooserParams)
        {
            try
            {
                var accepts = chooserParams?.GetAcceptTypes() ?? Array.Empty<string>();
                var wantsImages = accepts.Length == 0 || accepts.Any(a => string.IsNullOrWhiteSpace(a) || a.StartsWith("image/") || a.StartsWith("."));
                var multiple = chooserParams?.Mode == ChromeFileChooserMode.OpenMultiple;

                var pick = chooserParams?.CreateIntent() ?? new Intent(Intent.ActionGetContent).AddCategory(Intent.CategoryOpenable).SetType("*/*");
                pick.PutExtra(Intent.ExtraAllowMultiple, multiple);

                var chooser = Intent.CreateChooser(pick, (string?)null)!;

                // Also offer the camera when the field accepts images (and the user allows the camera).
                if (wantsImages && await MainThread.InvokeOnMainThreadAsync(RequestCameraAsync))
                {
                    var camera = CreateCameraIntent(activity);
                    if (camera is not null)
                    {
                        chooser.PutExtra(Intent.ExtraInitialIntents, new[] { camera });
                    }
                }

                await MainThread.InvokeOnMainThreadAsync(() => activity.StartActivityForResult(chooser, FileChooserRequestCode));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"File chooser failed: {ex}");
                Complete(null);
            }
        }

        private static async Task<bool> RequestCameraAsync()
        {
            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.Camera>();
            }

            return status == PermissionStatus.Granted;
        }

        private static Intent? CreateCameraIntent(Activity activity)
        {
            var intent = new Intent(MediaStore.ActionImageCapture);
            if (intent.ResolveActivity(activity.PackageManager!) is null)
            {
                return null;
            }

            // The photo is written to the app's cache folder, which MAUI's file provider already shares.
            var file = new Java.IO.File(activity.CacheDir, $"photo_{DateTime.UtcNow:yyyyMMddHHmmssfff}.jpg");
            var uri = AndroidX.Core.Content.FileProvider.GetUriForFile(activity, $"{activity.PackageName}.fileProvider", file);
            pendingCameraUri = uri;
            intent.PutExtra(MediaStore.ExtraOutput, uri);
            intent.AddFlags(ActivityFlags.GrantWriteUriPermission | ActivityFlags.GrantReadUriPermission);
            return intent;
        }

        /// <summary>Called from MainActivity.OnActivityResult.</summary>
        public static void HandleActivityResult(int requestCode, Result resultCode, Intent? data)
        {
            if (requestCode != FileChooserRequestCode)
            {
                return;
            }

            AndroidUri[]? result = null;
            if (resultCode == Result.Ok)
            {
                result = FileChooserParams.ParseResult((int)resultCode, data);
                // The camera app returns no data: the photo is in the file we gave it.
                if ((result is null || result.Length == 0) && pendingCameraUri is not null)
                {
                    result = new[] { pendingCameraUri };
                }
            }

            Complete(result);
        }

        private static void Complete(AndroidUri[]? result)
        {
            var callback = pendingCallback;
            pendingCallback = null;
            pendingCameraUri = null;
            callback?.OnReceiveValue(result);
        }

        // ---- Camera / microphone requested by the page (e.g. live capture) ------------------

        public override void OnPermissionRequest(PermissionRequest? request)
        {
            if (request is null)
            {
                return;
            }

            if (!AppSettings.IsInternal(request.Origin?.ToString()))
            {
                request.Deny();
                return;
            }

            _ = GrantMediaAsync(request);
        }

        private static async Task GrantMediaAsync(PermissionRequest request)
        {
            try
            {
                var granted = new List<string>();
                foreach (var resource in request.GetResources() ?? Array.Empty<string>())
                {
                    if (resource == PermissionRequest.ResourceVideoCapture &&
                        await MainThread.InvokeOnMainThreadAsync(RequestCameraAsync))
                    {
                        granted.Add(resource);
                    }
                    else if (resource == PermissionRequest.ResourceAudioCapture &&
                        await MainThread.InvokeOnMainThreadAsync(async () =>
                            await Permissions.RequestAsync<Permissions.Microphone>() == PermissionStatus.Granted))
                    {
                        granted.Add(resource);
                    }
                }

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (granted.Count > 0)
                    {
                        request.Grant(granted.ToArray());
                    }
                    else
                    {
                        request.Deny();
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Media permission failed: {ex}");
                MainThread.BeginInvokeOnMainThread(request.Deny);
            }
        }

        // ---- Location requested by the page ---------------------------------------------------

        public override void OnGeolocationPermissionsShowPrompt(string? origin, GeolocationPermissions.ICallback? callback)
        {
            if (callback is null)
            {
                return;
            }

            if (!AppSettings.IsInternal(origin))
            {
                callback.Invoke(origin, false, false);
                return;
            }

            _ = GrantLocationAsync(origin, callback);
        }

        private static async Task GrantLocationAsync(string? origin, GeolocationPermissions.ICallback callback)
        {
            var allowed = false;
            try
            {
                allowed = await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                    if (status != PermissionStatus.Granted)
                    {
                        status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                    }

                    return status == PermissionStatus.Granted;
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Location permission failed: {ex}");
            }

            MainThread.BeginInvokeOnMainThread(() => callback.Invoke(origin, allowed, false));
        }
    }
}
