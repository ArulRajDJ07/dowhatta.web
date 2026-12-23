using System.Text.Json;
using DoWhatta.Web.Platform.Service.ProductApi;
using DoWhatta.Web.Platform.Service.Runtime;
using Higgs.Blazor.Builder;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.DataProvider
{
    /// <summary>
    /// Choices for a snapshot field loaded from a Product API endpoint (DataLookupJson Mode "ProductApi", set by
    /// RuntimeFieldMapper from FieldDto.OptionsSource), e.g. GET api/product/lookups/apartments → [{"value","text"}].
    /// Scoped, so one per signed-in session (circuit): each list is fetched once and kept for the session; typing in an
    /// autocomplete filters the kept list instead of calling again. A failed call isn't kept, so the next open retries.
    /// </summary>
    public class ProductApiLookupHandler : IHiggsDataLookupHandler
    {
        private readonly IProductApiClient _api;
        private readonly Dictionary<string, Task<JsonElement?>> _lists = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _gate = new();

        public ProductApiLookupHandler(IProductApiClient api) => _api = api;

        public bool CanHandle(DataLookupDefinition lookup)
            => string.Equals(lookup.Mode, RuntimeFieldMapper.ProductApiLookupMode, StringComparison.OrdinalIgnoreCase);

        public async Task<IEnumerable<HiggsDataTemplate>> HandleAsync(HiggsField field, DataLookupDefinition lookup, string? search = null)
        {
            if (string.IsNullOrWhiteSpace(lookup.Url) || lookup.Url.Contains("://") || lookup.Url.StartsWith("//"))
                return Enumerable.Empty<HiggsDataTemplate>(); // only Product API paths

            var list = await ListAsync(lookup.Url.TrimStart('/'));
            return list is { } rows
                ? ToTemplates(rows, lookup.ValueField ?? "value", lookup.DisplayField ?? "text", search)
                : Enumerable.Empty<HiggsDataTemplate>();
        }

        // Fields that open at the same time share one call.
        private Task<JsonElement?> ListAsync(string path)
        {
            lock (_gate)
            {
                if (_lists.TryGetValue(path, out var pending)) return pending;
                var task = FetchAsync(path);
                // A call that failed straight away has already tried to forget itself, before it was stored: don't store it.
                if (!task.IsCompleted || task.Result != null) _lists[path] = task;
                return task;
            }
        }

        private async Task<JsonElement?> FetchAsync(string path)
        {
            var result = await _api.GetAsync<JsonElement>(_api.WithProduct(path));
            if (result.Succeeded) return result.Value;
            lock (_gate) _lists.Remove(path);
            return null;
        }

        /// <summary>Rows of a lookup response (an array, or an object with an items/data array) as choices.</summary>
        public static List<HiggsDataTemplate> ToTemplates(JsonElement response, string valueField, string textField, string? search = null)
        {
            var rows = response.ValueKind == JsonValueKind.Array ? response
                     : response.ValueKind == JsonValueKind.Object && (Find(response, "items") ?? Find(response, "data")) is { ValueKind: JsonValueKind.Array } inner ? inner
                     : default;
            if (rows.ValueKind != JsonValueKind.Array) return new();

            var list = new List<HiggsDataTemplate>();
            foreach (var row in rows.EnumerateArray())
            {
                string? value, text;
                if (row.ValueKind == JsonValueKind.Object)
                {
                    value = AsText(Find(row, valueField));
                    text = AsText(Find(row, textField)) ?? value;
                }
                else
                {
                    value = text = AsText(row);
                }
                if (value == null) continue;
                if (!string.IsNullOrWhiteSpace(search) && text?.Contains(search, StringComparison.OrdinalIgnoreCase) != true) continue;
                list.Add(new HiggsDataTemplate { Key = value, Value = value, Name = text });
            }
            return list;
        }

        private static JsonElement? Find(JsonElement o, string name)
        {
            foreach (var p in o.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p.Value;
            return null;
        }

        private static string? AsText(JsonElement? e) => e switch
        {
            null => null,
            { ValueKind: JsonValueKind.String } s => s.GetString(),
            { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined } => null,
            { } v => v.ToString(),
        };
    }
}
