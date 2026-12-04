using Microsoft.AspNetCore.Components;

namespace Higgs.Blazor.Foundation.Services;

/// <summary>
/// Manages layout state including loading indicators and breadcrumb navigation.
/// This service provides a centralized way to control layout elements across the application
/// without creating circular dependencies between components.
/// </summary>
public class LayoutManagerService
{
    #region Loading State

    private bool _isLoading;
    private string _loadingMessage = "Loading...";
    private int _loadingProgress;
    private RenderFragment? _customLoadingContent;

    /// <summary>
    /// Gets whether the loading indicator is currently visible.
    /// </summary>
    public bool IsLoading => _isLoading;

    /// <summary>
    /// Gets the current loading message.
    /// </summary>
    public string LoadingMessage => _loadingMessage;

    /// <summary>
    /// Gets the current loading progress (0-100).
    /// </summary>
    public int LoadingProgress => _loadingProgress;

    /// <summary>
    /// Gets the custom loading content to display.
    /// </summary>
    public RenderFragment? CustomLoadingContent => _customLoadingContent;

    #endregion

    #region Breadcrumb State

    private string _breadcrumbTitle = string.Empty;
    private RenderFragment? _breadcrumbActions;

    /// <summary>
    /// Gets the current breadcrumb title.
    /// </summary>
    public string BreadcrumbTitle => _breadcrumbTitle;

    /// <summary>
    /// Gets the current breadcrumb action buttons.
    /// </summary>
    public RenderFragment? BreadcrumbActions => _breadcrumbActions;

    #endregion

    #region Events

    /// <summary>
    /// Occurs when the loading state changes.
    /// </summary>
    public event Action? OnLoadingStateChanged;

    /// <summary>
    /// Occurs when the breadcrumb state changes.
    /// </summary>
    public event Action? OnBreadcrumbChanged;

    /// <summary>
    /// Occurs when any layout state changes (loading or breadcrumb).
    /// Subscribe to this for a single handler instead of multiple events.
    /// </summary>
    public event Action? OnStateChanged;

    #endregion

    #region Loading Methods

    /// <summary>
    /// Shows the loading indicator with the specified message and progress.
    /// </summary>
    /// <param name="message">The loading message to display.</param>
    /// <param name="progress">The progress percentage (0-100).</param>
    /// <param name="customContent">Optional custom content to display in the loader.</param>
    public void ShowLoading(string message = "Loading...", int progress = 0, RenderFragment? customContent = null)
    {
        _isLoading = true;
        _loadingMessage = message;
        _loadingProgress = Math.Clamp(progress, 0, 100);
        _customLoadingContent = customContent;
        NotifyLoadingStateChanged();
    }

    /// <summary>
    /// Updates the loading progress and message without hiding the loader.
    /// </summary>
    /// <param name="message">The updated loading message.</param>
    /// <param name="progress">The updated progress percentage (0-100).</param>
    public void UpdateLoadingProgress(string message, int progress)
    {
        if (!_isLoading)
        {
            return; // Only update if loading is active
        }

        _loadingMessage = message;
        _loadingProgress = Math.Clamp(progress, 0, 100);
        NotifyLoadingStateChanged();
    }

    /// <summary>
    /// Hides the loading indicator and resets the loading state.
    /// </summary>
    public void HideLoading()
    {
        _isLoading = false;
        _loadingMessage = "Loading...";
        _loadingProgress = 0;
        _customLoadingContent = null;
        NotifyLoadingStateChanged();
    }

    #endregion

    #region Breadcrumb Methods

    /// <summary>
    /// Sets the breadcrumb title and optional action buttons.
    /// </summary>
    /// <param name="title">The breadcrumb title to display.</param>
    /// <param name="actionButtons">Optional action buttons to display in the breadcrumb.</param>
    public void SetBreadcrumb(string title, RenderFragment? actionButtons = null)
    {
        _breadcrumbTitle = title ?? string.Empty;
        _breadcrumbActions = actionButtons;
        NotifyBreadcrumbChanged();
    }

    /// <summary>
    /// Updates only the breadcrumb action buttons without changing the title.
    /// </summary>
    /// <param name="actionButtons">The action buttons to display.</param>
    public void SetBreadcrumbActions(RenderFragment? actionButtons)
    {
        _breadcrumbActions = actionButtons;
        NotifyBreadcrumbChanged();
    }

    /// <summary>
    /// Clears the breadcrumb title and action buttons.
    /// </summary>
    public void ClearBreadcrumb()
    {
        _breadcrumbTitle = string.Empty;
        _breadcrumbActions = null;
        NotifyBreadcrumbChanged();
    }

    #endregion

    #region Utility Methods

    /// <summary>
    /// Resets all layout state (loading and breadcrumb).
    /// </summary>
    public void Reset()
    {
        HideLoading();
        ClearBreadcrumb();
    }

    #endregion

    #region Private Notification Methods

    private void NotifyLoadingStateChanged()
    {
        OnLoadingStateChanged?.Invoke();
        OnStateChanged?.Invoke();
    }

    private void NotifyBreadcrumbChanged()
    {
        OnBreadcrumbChanged?.Invoke();
        OnStateChanged?.Invoke();
    }

    #endregion
}
