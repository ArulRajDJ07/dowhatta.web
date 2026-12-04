using System;
using System.Linq;
using System.Text;
using System.Web;
using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Theme
{
    public class ThemeService
    {
        #region Theme Metadata

        public class Theme
        {
            public string Text { get; set; } = string.Empty;
            public string Value { get; set; } = string.Empty;
        }

        public static readonly Theme[] Themes =
        {
            new Theme { Text = "Default Theme", Value = "default" },
            new Theme { Text = "Dark Theme", Value = "dark" },
            new Theme { Text = "Software Theme", Value = "software" },
            new Theme { Text = "Humanistic Theme", Value = "humanistic" },
            new Theme { Text = "Standard Theme", Value = "standard" }
        };

        public const string DefaultTheme = "standard";
        public const string QueryParameter = "theme";

        #endregion

        #region Core State

        public string CurrentTheme { get; set; } = DefaultTheme;
        public string BaseThemepath { get; set; } = "_content/Higgs.Blazor.Theme";
        public Products Product { get; set; } = Products.Joshbrains;
        public AppTheme AppTheme { get; private set; } = AppTheme.Light;

        #endregion

        #region UI State (Studio / Layout)

        public bool IsSidebarCollapsed { get; private set; } = false;

        public bool IsDarkTheme => AppTheme == AppTheme.Dark;

        public event Action? OnChange;

        #endregion

        #region Theme Switching (Query Based)

        public void Initialize(NavigationManager navigationManager)
        {
            var uri = new Uri(navigationManager.ToAbsoluteUri(navigationManager.Uri).ToString());
            var query = HttpUtility.ParseQueryString(uri.Query);
            var value = query.Get(QueryParameter);

            if (!string.IsNullOrWhiteSpace(value) &&
                Themes.Any(t => t.Value == value))
            {
                CurrentTheme = value;
            }
        }

        public void Change(NavigationManager navigationManager, string theme)
        {
            var url = navigationManager.GetUriWithQueryParameter(QueryParameter, theme);
            navigationManager.NavigateTo(url, true);
        }

        #endregion

        #region UI Theme Setters (NEW)

        public void SetDarkTheme(bool enable)
        {
            AppTheme = enable ? AppTheme.Dark : AppTheme.Light;
            NotifyStateChanged();
        }

        public void SetSidebarCollapsed(bool collapsed)
        {
            IsSidebarCollapsed = collapsed;
            NotifyStateChanged();
        }

        #endregion

        #region Background Helpers (PREFERRED STYLE)

        public string backgroundImage(string url)
        {
            return $"background-image:url({ResolvePath(url)})";
        }

        public string background(string url)
        {
            return $"background:url({ResolvePath(url)})";
        }

        public string url(string relativePath)
        {
            return ResolvePath(relativePath);
        }

        #endregion

        #region Internal Helpers

        private string ResolvePath(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return string.Empty;

            url = url.TrimStart('/');

            var builder = new StringBuilder();

            switch (Product)
            {
                case Products.Joshbrains:
                    builder.Append($"{BaseThemepath}/appthemes/portal/");
                    break;

                case Products.KonnetIn:
                case Products.Storewings:
                    builder.Append($"{BaseThemepath}/appthemes/mobile/");
                    break;

                case Products.appstudio:
                    builder.Append($"{BaseThemepath}/appthemes/mobile/");
                    break;
            }

            return $"{builder}{url}";
        }

        #endregion

        #region Notify

        private void NotifyStateChanged()
        {
            OnChange?.Invoke();
        }

        #endregion
    }
}
