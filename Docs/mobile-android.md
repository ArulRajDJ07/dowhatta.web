# DoWhatta mobile (Android)

`DoWhatta.Mobile` is a .NET MAUI app that shows the live site in a plain `WebView`
(not `BlazorWebView`), so a web deployment shows up in the app with no new store release.

## Which site it opens
`DoWhattaStartUrl` and `ApplicationTitle` in `DoWhatta.Mobile.csproj` (default: Konnet,
`https://konnet.azurewebsites.net/`). Build another product with the same app:

    dotnet publish DoWhatta.Mobile -f net10.0-android -c Release \
      -p:DoWhattaStartUrl=https://studio.example.com/ -p:ApplicationTitle=Studio -p:ApplicationId=com.dowhatta.studio

Only the start site's own pages stay in the app. Links to other sites, `tel:` and `mailto:` open in the phone's apps.

## Icon, splash and colours
Per product, in `DoWhatta.Mobile/Resources/Brand/<Product>/`: `icon_foreground.png` (whole logo, transparent, inside the adaptive-icon safe area),
`splash.png` (mark for Android's own splash, which shows only a small centred picture) and `logo.png` (full logo on the in-app loading screen,
which stays until the first page has loaded). Pick them with `-p:DoWhattaBrandFolder=Resources\Brand\Studio -p:DoWhattaBrandColor=#FFFFFF`.

## What the app does
- Upload: file inputs open the system picker for photos and documents, plus the camera for image fields.
- Camera, microphone and location are asked for when the site first uses them (own site only).
- Back button goes back through the site, and leaves the app from the first page.
- No connection or site unreachable: a "Try again" screen instead of a blank page.
- Cookies and local storage are kept (cookies are flushed to disk when the app is paused).
- Notifications: not included yet.

## GitHub Actions build
`.github/workflows/mobile-android.yml` (run it from the Actions tab, or push a change under `DoWhatta.Mobile/`).
Download the `dowhatta-mobile-apk` (install on a phone) and `dowhatta-mobile-aab` (Google Play) artifacts from the run.
Without secrets only a debug-signed APK is built (installs, but cannot update over an older build; no AAB).

### Create the upload key once (keep the file and passwords safe, outside the repository)

    keytool -genkeypair -v -keystore dowhatta-upload.keystore -alias dowhatta-upload \
      -keyalg RSA -keysize 2048 -validity 10000

Then in GitHub: repository Settings > Secrets and variables > Actions > New repository secret:

| Secret | Value |
| --- | --- |
| `ANDROID_KEYSTORE_BASE64` | PowerShell: `[Convert]::ToBase64String([IO.File]::ReadAllBytes("dowhatta-upload.keystore"))` (Linux/macOS: `base64 -w0 dowhatta-upload.keystore`) |
| `ANDROID_KEY_ALIAS` | `dowhatta-upload` |
| `ANDROID_KEYSTORE_PASSWORD` | the keystore password you chose |
| `ANDROID_KEY_PASSWORD` | the key password you chose |

With the key in place every run signs the APK and AAB with it, so new APKs install over old ones.
In the Play Console use Play App Signing and upload the AAB signed with this upload key; losing the key is recoverable, so back it up anyway.
The version code is the workflow run number, so it rises with every build as Play requires.

## Note
`DoWhatta.Mobile/konnet.keystore` is committed in this repository and the project file points at it for local
Release builds. The workflow ignores it. Treat it as exposed: do not use it for the Play Store, and consider removing it from git.
Also, `Mobile/DoWhatta.Mobile` is an older copy of the template pointing at StoreWings; it is not used.
