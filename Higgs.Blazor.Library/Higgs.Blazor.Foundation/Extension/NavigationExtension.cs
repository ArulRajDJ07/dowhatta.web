using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace Higgs.Blazor.Foundation.Extension
{
    public static class NavigationExtensions
    {
        private static readonly ConcurrentDictionary<string, object> _appState = new();

        #region  Query String 

        public static void NavigateWithQuery<T>(this NavigationManager navManager, string url, T parameters)
        {
            var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var query = props
                .Select(p => $"{p.Name}={Uri.EscapeDataString(p.GetValue(parameters)?.ToString() ?? string.Empty)}");
            navManager.NavigateTo($"{url}?{string.Join("&", query)}");
        }

        public static T GetQueryParameters<T>(this NavigationManager navManager) where T : new()
        {
            var uri = new Uri(navManager.Uri);
            var queryParams = QueryHelpers.ParseQuery(uri.Query);
            T result = new();
            foreach (var prop in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (queryParams.TryGetValue(prop.Name, out var value))
                    prop.SetValue(result, Convert.ChangeType(value.ToString(), prop.PropertyType));
            }
            return result;
        }

        #endregion

        #region  AppState / Payload 

        private static string GetPageScopedKey(NavigationManager navManager, string key)
        {
            var page = new Uri(navManager.Uri).AbsolutePath;
            return $"{page}:{key}";
        }

        public static void SetAppState<T>(this NavigationManager navManager, string key, T value)
        {
            var scopedKey = GetPageScopedKey(navManager, key);
            _appState[scopedKey] = value!;
        }

        public static T? GetAppState<T>(this NavigationManager navManager, string key, bool removeAfterRead = false)
        {
            var scopedKey = GetPageScopedKey(navManager, key);
            if (_appState.TryGetValue(scopedKey, out var value) && value is T typed)
            {
                if (removeAfterRead)
                    _appState.TryRemove(scopedKey, out _);
                return typed;
            }
            return default;
        }

        public static void NavigateWithAppState<T>(this NavigationManager navManager, string url, string key, T value)
        {
            var scopedKey = $"{url}:{key}";
            _appState[scopedKey] = value!;
            navManager.NavigateTo($"{url}?stateKey={key}");
        }

        public static T? GetAppStateFromUri<T>(this NavigationManager navManager, bool removeAfterRead = false)
        {
            var uri = new Uri(navManager.Uri);
            var queryParams = QueryHelpers.ParseQuery(uri.Query);

            if (queryParams.TryGetValue("stateKey", out var key))
                return navManager.GetAppState<T>(key!, removeAfterRead);

            return default;
        }

        #endregion

        #region  Payload Methods 

        private const int PayloadSizeThreshold = 1024; // 1KB

        public static void NavigateWithPayload<T>(this NavigationManager navManager, string url, T data, string key = "default")
        {
            var json = JsonSerializer.Serialize(data);
            if (json.Length < PayloadSizeThreshold)
            {
                var encoded = Uri.EscapeDataString(json);
                navManager.NavigateTo($"{url}?payload={encoded}");
            }
            else
            {
                navManager.SetAppState(key, data);
                navManager.NavigateTo($"{url}?payloadKey={key}", forceLoad: true);
            }
        }

        public static T? GetPayload<T>(this NavigationManager navManager, string key = "default", bool removeAfterRead = true)
        {
            var uri = new Uri(navManager.Uri);
            var queryParams = QueryHelpers.ParseQuery(uri.Query);

            // Large payload via AppState
            if (queryParams.TryGetValue("payloadKey", out var keyFromUrl))
                return navManager.GetAppState<T>(keyFromUrl!, removeAfterRead);

            // Small payload via query JSON
            if (queryParams.TryGetValue("payload", out var encoded))
            {
                var json = Uri.UnescapeDataString(encoded!);
                return JsonSerializer.Deserialize<T>(json);
            }

            // Fallback: page-scoped key
            return navManager.GetAppState<T>(key, removeAfterRead);
        }

        #endregion
    }
}





