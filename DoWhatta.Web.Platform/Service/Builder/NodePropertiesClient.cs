using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Settings;
using Higgs.Blazor;
using Higgs.Blazor.Common;
using Higgs.Blazor.Foundation.Common.ResponseModel;
using Higgs.Blazor.Foundation.Http;

namespace DoWhatta.Web.Platform.Service.Builder
{
    public enum PropertyKind { Page, Section, Field }

    /// <summary>
    /// Reads and saves the properties of a page, section or field through the existing Platform API.
    /// The API update copies every property of the body onto the row, so a save always sends the whole
    /// current row back with only the edited properties changed. Nothing here is specific to one product.
    /// </summary>
    public class NodePropertiesClient(IHttpServiceClient http, DoWhattaAPISetting settings)
    {
        public record Result(bool Ok, string? Error);

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private string Url(string path) => (settings.BaseUrl ?? string.Empty).TrimEnd('/') + "/" + path;

        private static string Controller(PropertyKind k) => k switch
        {
            PropertyKind.Page => "FeaturePages",
            PropertyKind.Section => "PageSection",
            _ => "PageField"
        };

        // Rows of one parent: pages of a feature, sections of a page, fields of a section.
        private static string ListPath(PropertyKind k, int parentId) => k switch
        {
            PropertyKind.Page => $"FeaturePages/{parentId}/Feature",
            PropertyKind.Section => $"PageSection/{parentId}/FeaturePage",
            _ => $"PageField/{parentId}/PageSection"
        };

        /// <summary>All rows of one parent, as the API holds them.</summary>
        public async Task<(JsonArray? Rows, string? Error)> ListAsync(PropertyKind kind, int parentId)
        {
            var r = await http.GetAllAsync<string>(Url(ListPath(kind, parentId)));
            if (r?.IsSuccessful != true) return (null, Message(r));
            try
            {
                if (JsonNode.Parse(r.ContentString ?? "[]") is JsonArray rows) return (rows, null);
            }
            catch (JsonException) { }
            return (null, "The API answer could not be read.");
        }

        /// <summary>The current row, as the API holds it. Null when the row is not found.</summary>
        public async Task<(JsonObject? Row, string? Error)> GetAsync(PropertyKind kind, int id, int parentId)
        {
            var (rows, error) = await ListAsync(kind, parentId);
            if (rows == null) return (null, error);
            var row = rows.OfType<JsonObject>().FirstOrDefault(o => (int?)o["id"] == id);
            return row == null ? (null, "This item was not found. It may have been removed.") : (row, null);
        }

        /// <summary>Saves the whole row. The field type goes back as a number.</summary>
        public async Task<Result> SaveAsync(PropertyKind kind, JsonObject row)
        {
            var id = (int?)row["id"] ?? 0;
            if (id == 0) return new Result(false, "This item has no id yet.");
            // The API reads the field type as a number but sends it back as a name. HiggsFieldType has the same names and numbers.
            if (kind == PropertyKind.Field && row["fieldType"] is JsonValue ft && ft.TryGetValue<string>(out var typeName) && !string.IsNullOrEmpty(typeName))
            {
                if (int.TryParse(typeName, out var typeNumber)) row["fieldType"] = typeNumber;
                else if (Enum.TryParse<HiggsFieldType>(typeName, true, out var parsed)) row["fieldType"] = (int)parsed;
                else return new Result(false, $"Unknown field type \"{typeName}\".");
            }
            var r = await http.PutAsync<string>(Url($"{Controller(kind)}/{id}"), row.ToJsonString(Json));
            return r?.IsSuccessful == true ? new Result(true, null) : new Result(false, Message(r));
        }

        /// <summary>The API removes the row with a soft delete (it is marked inactive, not erased).</summary>
        public async Task<Result> DeleteAsync(PropertyKind kind, int id)
        {
            var r = await http.DeleteAsync<string>(Url($"{Controller(kind)}/{id}"));
            return r?.IsSuccessful == true ? new Result(true, null) : new Result(false, Message(r));
        }

        /// <summary>Returns an error text when the text is not valid JSON; null when it is valid or empty.</summary>
        public static string? CheckJson(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            try { using var _ = JsonDocument.Parse(text); return null; }
            catch (JsonException e) { return "Not valid JSON: " + e.Message; }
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
