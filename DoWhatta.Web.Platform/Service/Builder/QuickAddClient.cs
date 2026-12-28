using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Settings;
using Higgs.Blazor.Foundation.Common.ResponseModel;
using Higgs.Blazor.Foundation.Http;

namespace DoWhatta.Web.Platform.Service.Builder
{
    /// <summary>
    /// Adds a feature, page, section or field with the standard fields only, straight through the Platform API.
    /// Used when the parent has no OnLoad/OnRender workflow to draw the usual inspector form (a new product, for example).
    /// </summary>
    public class QuickAddClient(IHttpServiceClient http, DoWhattaAPISetting settings)
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public record Result(bool Ok, string? Error);

        private string Url(string controller) => (settings.BaseUrl ?? string.Empty).TrimEnd('/') + "/" + controller;

        private static string Code(string name) => new string(name.Where(char.IsLetterOrDigit).ToArray());

        public Task<Result> AddFeatureAsync(int productId, string name, string? description, int order) =>
            Post("ProductFeature", new
            {
                productId, featureName = name, featureMenu = name, featureCode = Code(name).ToUpperInvariant(),
                description, featureOrder = order, isActive = true, hasFeatureMenu = true
            });

        public Task<Result> AddPageAsync(int productId, int featureId, string title, string? slug, string? description, int order) =>
            Post("FeaturePages", new
            {
                productId, productFeatureId = featureId, pageTitle = title,
                slug = string.IsNullOrWhiteSpace(slug) ? null : slug.Trim(),
                entityName = Code(title), description, displayOrder = order, isVisible = true, showInMenu = true, isActive = true
            });

        public Task<Result> AddSectionAsync(int pageId, string title, string? description, int order) =>
            Post("PageSection", new
            {
                featurePageId = pageId, pageTitle = title, entityName = Code(title), description,
                displayOrder = order, isVisible = true, isActive = true
            });

        public Task<Result> AddFieldAsync(int sectionId, string label, int fieldType, bool required, int order) =>
            Post("PageField", new
            {
                pageSectionId = sectionId, fieldName = label, entityFieldName = Code(label), fieldType,
                isRequired = required, displayOrder = order, isVisible = true, isActive = true
            });

        private async Task<Result> Post(string controller, object body)
        {
            ResponseBase<string>? r = await http.PostDataAsync<string>(Url(controller), JsonSerializer.Serialize(body, Json));
            if (r?.IsSuccessful == true) return new Result(true, null);
            return new Result(false, Message(r));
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
