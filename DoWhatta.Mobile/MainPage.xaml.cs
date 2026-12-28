namespace DoWhatta.Mobile
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();

            BackgroundColor = AppSettings.BrandColor;
            loadingView.BackgroundColor = AppSettings.BrandColor;
            offlineView.BackgroundColor = AppSettings.BrandColor;
            brandLogo.Source = ImageSource.FromStream(ct => FileSystem.OpenAppPackageFileAsync("brand_logo.png"));

            webView.Navigating += OnWebViewNavigating;
            webView.Navigated += OnWebViewNavigated;
            LoadStartPage();
        }

        private void LoadStartPage()
        {
            offlineView.IsVisible = false;
            ShowLoading();
            webView.Source = AppSettings.StartUrl;
        }

        private int loadingGeneration;

        private void ShowLoading()
        {
            loadingView.IsVisible = true;
            slowHint.IsVisible = false;
            var generation = ++loadingGeneration;
            Dispatcher.StartTimer(TimeSpan.FromSeconds(8), () =>
            {
                if (generation == loadingGeneration && loadingView.IsVisible)
                {
                    slowHint.IsVisible = true;
                }

                return false;
            });
        }

        private void HideLoading()
        {
            loadingGeneration++;
            loadingView.IsVisible = false;
        }

        private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
        {
            if (AppSettings.IsInternal(e.Url))
            {
                return;
            }

            // Other sites, tel:, mailto:, maps and so on open in the phone's own apps, not in this window.
            e.Cancel = true;
            _ = OpenExternallyAsync(e.Url);
        }

        private static async Task OpenExternallyAsync(string url)
        {
            try
            {
                await Launcher.Default.OpenAsync(url);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Could not open {url}: {ex.Message}");
            }
        }

        private void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine($"Navigated to: {e.Url} with result: {e.Result}");
            HideLoading();
            offlineView.IsVisible = e.Result != WebNavigationResult.Success && !IsConnected();
            if (e.Result != WebNavigationResult.Success && !offlineView.IsVisible)
            {
                // Connected but the page failed (server asleep or restarting): same screen, honest message.
                offlineTitle.Text = $"{AppSettings.AppName} is not reachable right now";
                offlineView.IsVisible = true;
            }
            else if (offlineView.IsVisible)
            {
                offlineTitle.Text = "No internet connection";
            }
        }

        private static bool IsConnected() => Connectivity.Current.NetworkAccess == NetworkAccess.Internet;

        private void OnRetryClicked(object? sender, EventArgs e) => LoadStartPage();

        /// <summary>The phone's Back button walks back through the site, and only leaves the app from the first page.</summary>
        protected override bool OnBackButtonPressed()
        {
            if (!offlineView.IsVisible && webView.CanGoBack)
            {
                webView.GoBack();
                return true;
            }

            return base.OnBackButtonPressed();
        }
    }
}
