using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.WebUtilities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Higgs.Blazor.Common
{
    public abstract class HiggsPageActionBase<T> : ComponentBase, IDisposable
    {
        #region Parameters & Events
        [Parameter] public EventCallback<T> OnSaveRequested { get; set; }
        [Parameter] public EventCallback<Guid> OnDeleteRequested { get; set; }
        [Parameter] public EventCallback OnRefreshRequested { get; set; }
        #endregion

        #region Services
        [Inject] protected NavigationManager PageNavigator { get; set; } = default!;
        #endregion

        #region Properties
        protected bool IsLoading { get; set; } = true;
        protected bool IsSuccess { get; set; } = false;
        protected string ErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// Holds all query string values as key-value pairs
        /// </summary>
        protected Dictionary<string, object> PageSettings { get; private set; } = new();
        #endregion

        #region Lifecycle Methods
        protected override void OnInitialized()
        {
            LoadQueryParameters();
            ApplyPageSettings(PageSettings);
            PageNavigator.LocationChanged += OnLocationChanged;
            base.OnInitialized();
        }

        protected override async Task OnParametersSetAsync()
        {
            try
            {
                LoadQueryParameters();
                ApplyPageSettings(PageSettings);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Parameter error: {ex.Message}";
            }

            await base.OnParametersSetAsync();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                try
                {
                    SetAppSettings();
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"Error loading settings: {ex.Message}";
                }
                finally
                {
                    IsLoading = false;
                    await InvokeAsync(StateHasChanged);
                }
            }

            await base.OnAfterRenderAsync(firstRender);
        }
        #endregion

        #region Event Handlers
        protected async Task InvokeSaveAsync(T item)
        {
            if (OnSaveRequested.HasDelegate)
                await OnSaveRequested.InvokeAsync(item);
        }

        protected async Task InvokeDeleteAsync(Guid id)
        {
            if (OnDeleteRequested.HasDelegate)
                await OnDeleteRequested.InvokeAsync(id);
        }

        protected async Task InvokeRefreshAsync()
        {
            if (OnRefreshRequested.HasDelegate)
                await OnRefreshRequested.InvokeAsync();
        }

        protected void NavigateTo(string url)
        {
            PageNavigator.NavigateTo(url);
        }
        #endregion

        #region Query Parameter Handling
        private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
        {
            LoadQueryParameters();
            ApplyPageSettings(PageSettings);
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Reads current URL query string into PageSettings dictionary
        /// </summary>
        protected void LoadQueryParameters()
        {
            PageSettings.Clear();

            var uri = new Uri(PageNavigator.Uri);
            var queryParams = QueryHelpers.ParseQuery(uri.Query);

            foreach (var kvp in queryParams)
            {
                PageSettings[kvp.Key] = kvp.Value.Count > 1
                    ? string.Join(",", kvp.Value)
                    : kvp.Value.ToString()!;
            }
        }

        /// <summary>
        /// Safely gets a query parameter value as T (nullable for value types)
        /// </summary>
        protected T? GetQueryParameter<T>(string key)
        {
            if (PageSettings.TryGetValue(key, out var value))
            {
                try
                {
                    if (value is T castValue)
                        return castValue;

                    return (T)Convert.ChangeType(value, typeof(T));
                }
                catch
                {
                    return default;
                }
            }
            return default;
        }
        #endregion

        #region Abstract / Virtual Methods
        /// <summary>
        /// Called on first render to set up initial settings
        /// </summary>
        protected virtual void SetAppSettings() { }

        /// <summary>
        /// Called whenever query string / parameters change
        /// </summary>
        /// <param name="settings">Dictionary of query parameters</param>
        protected virtual void ApplyPageSettings(Dictionary<string, object> settings) { }
        #endregion

        #region IDisposable
        public void Dispose()
        {
            PageNavigator.LocationChanged -= OnLocationChanged;
        }
        #endregion
    }
}
