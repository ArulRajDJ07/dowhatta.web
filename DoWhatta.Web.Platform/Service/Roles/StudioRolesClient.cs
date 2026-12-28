using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DoWhatta.Web.Platform.Service.Settings;
using Higgs.Blazor.Foundation.Common.ResponseModel;
using Higgs.Blazor.Foundation.Http;

namespace DoWhatta.Web.Platform.Service.Roles
{
    public class RoleAccessItem
    {
        public int FeatureId { get; set; }
        public int? PageId { get; set; }
        public bool CanEdit { get; set; }
    }

    public class ProductRole
    {
        public int RoleId { get; set; }
        public int ProductId { get; set; }
        public string RoleKey { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public List<RoleAccessItem> Access { get; set; } = new();
    }

    /// <summary>Result of a role call: the role, or a message to show.</summary>
    public class RoleOutcome
    {
        public ProductRole? Role { get; set; }
        public string? Error { get; set; }
        public bool Ok => Error == null;
    }

    /// <summary>A product's roles and what each role may open: api/studio/products/{id}/roles.</summary>
    public class StudioRolesClient(IHttpServiceClient http, DoWhattaAPISetting settings)
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private string Url(int productId, string? tail = null)
        {
            var baseUrl = settings.BaseUrl ?? string.Empty;
            var i = baseUrl.LastIndexOf("api/platform", StringComparison.OrdinalIgnoreCase);
            var root = i >= 0 ? baseUrl.Substring(0, i) + "api/studio/" : baseUrl.TrimEnd('/') + "/api/studio/";
            return $"{root}products/{productId}/roles" + (tail == null ? "" : "/" + tail);
        }

        public async Task<List<ProductRole>> ListAsync(int productId)
        {
            var r = await http.GetAllAsync<string>(Url(productId));
            if (r?.IsSuccessful == true && !string.IsNullOrWhiteSpace(r.ContentString))
                return JsonSerializer.Deserialize<List<ProductRole>>(r.ContentString, Json) ?? new();
            return new();
        }

        /// <summary>Creates the role (roleId 0) or updates it. Access is sent with it, so one save does everything.</summary>
        public async Task<RoleOutcome> SaveAsync(int productId, ProductRole role)
        {
            var body = JsonSerializer.Serialize(new
            {
                role.RoleKey, role.Name, role.Description, role.DisplayOrder, role.Access
            }, Json);
            var r = role.RoleId == 0
                ? await http.PostDataAsync<string>(Url(productId), body)
                : await http.PutAsync<string>(Url(productId, role.RoleId.ToString()), body);
            return Read(r);
        }

        public async Task<RoleOutcome> DeleteAsync(int productId, int roleId)
        {
            var r = await http.DeleteAsync<string>(Url(productId, roleId.ToString()));
            return r?.IsSuccessful == true ? new RoleOutcome() : new RoleOutcome { Error = Message(r) };
        }

        private static RoleOutcome Read(ResponseBase<string>? r)
        {
            if (r == null) return new RoleOutcome { Error = "No response from the API." };
            if (r.IsSuccessful && !string.IsNullOrWhiteSpace(r.ContentString))
                return new RoleOutcome { Role = JsonSerializer.Deserialize<ProductRole>(r.ContentString, Json) };
            return new RoleOutcome { Error = Message(r) };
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
