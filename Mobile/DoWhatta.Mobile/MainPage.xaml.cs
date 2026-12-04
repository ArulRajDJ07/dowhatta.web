namespace DoWhatta.Mobile
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
            
            webView.Navigated += OnWebViewNavigated;
            webView.Navigating += OnWebViewNavigating;
        }

        private void OnWebViewNavigating(object sender, WebNavigatingEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine($"Navigating to: {e.Url}");
        }

        private void OnWebViewNavigated(object sender, WebNavigatedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine($"Navigated to: {e.Url} with result: {e.Result}");
            
            if (e.Result != WebNavigationResult.Success)
            {
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    await DisplayAlert("Navigation Error", $"Failed to load page: {e.Result}", "OK");
                });
            }
        }
    }
}
