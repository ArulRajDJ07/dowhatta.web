using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Higgs.Blazor.Components.Platform.Basic
{
    public class HiggsAppStateService : IDisposable
    {
        #region Private Fields

        private readonly NavigationManager _navigationManager;
        private readonly Stack<string> _navigationHistory = new();
        private string _pageTitle = string.Empty;
        private string? _customPageTitle;

        #endregion

        #region Public Properties

        public string CurrentPage { get; private set; } = "/";
        public bool IsSidebarVisible { get; private set; }
        public bool IsHeaderVisible { get; private set; } = true;

        /// <summary>
        /// Computed page title — returns custom title if set, otherwise derived from path.
        /// </summary>
        public string PageTitle
        {
            get => !string.IsNullOrWhiteSpace(_customPageTitle)
                ? _customPageTitle!
                : _pageTitle;

            private set
            {
                if (_pageTitle != value)
                {
                    _pageTitle = value;
                    OnTitleChanged?.Invoke(value);
                }
            }
        }

        #endregion

        #region Events

        public event Action<string>? OnTitleChanged;
        public event Action<bool>? OnSidebarChanged;
        public event Action<bool>? OnHeaderVisibilityChanged;
        public event Action<string>? OnPageChanged;

        #endregion

        #region Constructor

        public HiggsAppStateService(NavigationManager navigationManager)
        {
            _navigationManager = navigationManager;
            _navigationManager.LocationChanged += HandleLocationChanged;

            // Initialize state
            TrackNavigation(_navigationManager.Uri);
        }

        #endregion

        #region Navigation Tracking

        private void HandleLocationChanged(object? sender, LocationChangedEventArgs e)
        {
            // Reset custom title on navigation
            _customPageTitle = null;

            TrackNavigation(e.Location);
        }

        private void TrackNavigation(string uri)
        {
            var relativePath = _navigationManager.ToBaseRelativePath(uri);
            if (string.IsNullOrEmpty(relativePath))
                relativePath = "/";

            if (_navigationHistory.Count == 0 || _navigationHistory.Peek() != relativePath)
                _navigationHistory.Push(relativePath);

            CurrentPage = relativePath;

            // Generate fallback title from path
           // GenerateTitleFromPath(relativePath);

            OnPageChanged?.Invoke(relativePath);
        }

        public void GoBack()
        {
            if (_navigationHistory.Count > 1)
            {
                _navigationHistory.Pop();
                var previous = _navigationHistory.Peek();
                _navigationManager.NavigateTo(previous);
            }
            else
            {
                _navigationManager.NavigateTo("/");
            }
        }

        #endregion

        #region Sidebar Controls

        public void ToggleSidebar()
        {
            IsSidebarVisible = !IsSidebarVisible;
            OnSidebarChanged?.Invoke(IsSidebarVisible);
        }

        public void ShowSidebar()
        {
            IsSidebarVisible = true;
            OnSidebarChanged?.Invoke(IsSidebarVisible);
        }

        public void HideSidebar()
        {
            IsSidebarVisible = false;
            OnSidebarChanged?.Invoke(IsSidebarVisible);
        }

        #endregion

        #region Header Controls

        public void ShowHeader()
        {
            IsHeaderVisible = true;
            OnHeaderVisibilityChanged?.Invoke(IsHeaderVisible);
        }

        public void HideHeader()
        {
            IsHeaderVisible = false;
            OnHeaderVisibilityChanged?.Invoke(IsHeaderVisible);
        }

        #endregion

        #region Title Management

        /// <summary>
        /// Sets a custom title for the current page. If null or empty, reverts to generated title.
        /// </summary>
        public void SetCustomTitle(string? title)
        {
            _customPageTitle = string.IsNullOrWhiteSpace(title) ? null : title;
            OnTitleChanged?.Invoke(PageTitle);
        }

        /// <summary>
        /// Clears the custom title so the default (path-based) title is shown.
        /// </summary>
        public void ClearCustomTitle()
        {
            _customPageTitle = null;
            OnTitleChanged?.Invoke(PageTitle);
        }

        public void GenerateTitleFromPath(string? pathOrTitle = null)
        {
            if (string.IsNullOrWhiteSpace(pathOrTitle))
            {
                PageTitle = "Home";
                return;
            }

            // If it's a readable title already (no / or .)
            if (!pathOrTitle.Contains("/") && !pathOrTitle.Contains("."))
            {
                PageTitle = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(pathOrTitle.Replace("-", " "));
                return;
            }

            // Else derive from URL path
            var segments = pathOrTitle.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length > 0)
            {
                var lastSegment = segments[^1];
                PageTitle = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(lastSegment.Replace("-", " "));
            }
            else
            {
                PageTitle = "Home";
            }
        }

        #endregion

        #region IDisposable

        public void Dispose()
        {
            _navigationManager.LocationChanged -= HandleLocationChanged;
        }

        #endregion
    }
}
