using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Settings;
using Higgs.Blazor.Foundation.Common.ResponseModel;
using Higgs.Blazor.Foundation.Http;

namespace DoWhatta.Web.Platform.Service.Menus
{
    /// <summary>The API sends these as names ("Portal", "Category"); numbers are accepted too.</summary>
    public enum MenuPlatform { Portal = 2, Mobile = 3 }
    public enum MenuKind { Category = 1, Menu = 2 }

    /// <summary>One row of ProductNavigation. A Category groups menus; a Menu opens a page.</summary>
    public class MenuItem
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))] public MenuPlatform Platform { get; set; } = MenuPlatform.Portal;
        public int? ParentId { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))] public MenuKind NavigationType { get; set; } = MenuKind.Menu;
        public string NavigationGroup { get; set; } = "Application";
        public string Name { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public string? Route { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsVisible { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public int? ProductFeatureId { get; set; }
        public int? FeaturePageId { get; set; }

        public MenuItem Copy() => (MenuItem)MemberwiseClone();
    }

    public class MenuOutcome
    {
        public MenuItem? Item { get; set; }
        public string? Error { get; set; }
        public bool Ok => Error == null;
    }

    /// <summary>Menus (ProductNavigation) through api/platform/ProductNavigation.</summary>
    public class StudioMenusClient(IHttpServiceClient http, DoWhattaAPISetting settings)
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private string Url(string? tail = null) =>
            (settings.BaseUrl ?? string.Empty).TrimEnd('/') + "/ProductNavigation" + (tail == null ? "" : "/" + tail);

        public async Task<List<MenuItem>> ListAsync(int productId)
        {
            var r = await http.GetAllAsync<string>(Url("GetAll"));
            if (r?.IsSuccessful == true && !string.IsNullOrWhiteSpace(r.ContentString))
                return (JsonSerializer.Deserialize<List<MenuItem>>(r.ContentString, Json) ?? new())
                    .Where(m => m.ProductId == productId).ToList();
            return new();
        }

        public async Task<MenuOutcome> SaveAsync(MenuItem item)
        {
            var body = JsonSerializer.Serialize(item, Json);
            var r = item.Id == 0
                ? await http.PostDataAsync<string>(Url(), body)
                : await http.PutAsync<string>(Url(item.Id.ToString()), body);
            if (r?.IsSuccessful == true)
                return new MenuOutcome { Item = string.IsNullOrWhiteSpace(r.ContentString) ? item : JsonSerializer.Deserialize<MenuItem>(r.ContentString, Json) };
            return new MenuOutcome { Error = Message(r) };
        }

        public async Task<MenuOutcome> DeleteAsync(int id)
        {
            var r = await http.DeleteAsync<string>(Url(id.ToString()));
            return r?.IsSuccessful == true ? new MenuOutcome() : new MenuOutcome { Error = Message(r) };
        }

        private static string Message(ResponseBase<string>? r)
        {
            if (r == null) return "No response from the API.";
            var text = r.ContentString;
            if (!string.IsNullOrWhiteSpace(text))
            {
                try
                {
                    using var doc = JsonDocument.Parse(text);
                    foreach (var name in new[] { "message", "detail", "title" })
                        if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty(name, out var m)) return m.ToString();
                }
                catch (JsonException) { return text.Length > 200 ? text[..200] : text; }
            }
            return r.ToError() ?? $"The API answered HTTP {r.ResponseCode}.";
        }
    }
}
