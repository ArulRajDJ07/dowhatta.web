using System.Text.Json;
using Higgs.Blazor.Builder;
using Higgs.Blazor.Common;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.DataProvider
{
    public class HiggsDataDispatcher : IHiggsDataDispatcher
    {
        private readonly IEnumerable<IHiggsDataLookupHandler> _handlers;

        public HiggsDataDispatcher(IEnumerable<IHiggsDataLookupHandler> handlers)
        {
            _handlers = handlers;
        }

        public async Task<IEnumerable<HiggsDataTemplate>> LoadDataAsync(
            HiggsField field,
            string? search = null)
        {
            if (field == null)
                return Enumerable.Empty<HiggsDataTemplate>();

            // Fixed options from metadata (OptionsJson), e.g. ["Bike","Car"] or [{"value":"1","name":"Bike"}].
            if (string.IsNullOrWhiteSpace(field.DataLookupJson))
                return FromOptionsJson(field.OptionsJson);

            var lookup = JsonSerializer.Deserialize<DataLookupDefinition>(
                field.DataLookupJson!,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (lookup == null)
                return Enumerable.Empty<HiggsDataTemplate>();

            var handler = _handlers.FirstOrDefault(h => h.CanHandle(lookup));
            if (handler == null)
                return Enumerable.Empty<HiggsDataTemplate>();

            return await handler.HandleAsync(field, lookup, search);
        }

        private static IEnumerable<HiggsDataTemplate> FromOptionsJson(string? optionsJson)
        {
            if (string.IsNullOrWhiteSpace(optionsJson))
                return Enumerable.Empty<HiggsDataTemplate>();
            try
            {
                using var doc = JsonDocument.Parse(optionsJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Array)
                    return Enumerable.Empty<HiggsDataTemplate>();

                var list = new List<HiggsDataTemplate>();
                foreach (var o in doc.RootElement.EnumerateArray())
                {
                    if (o.ValueKind == JsonValueKind.String)
                    {
                        var s = o.GetString();
                        list.Add(new HiggsDataTemplate(s, s, s));
                    }
                    else if (o.ValueKind == JsonValueKind.Object)
                    {
                        string? Prop(params string[] names)
                        {
                            foreach (var p in o.EnumerateObject())
                                if (names.Any(n => string.Equals(n, p.Name, StringComparison.OrdinalIgnoreCase)))
                                    return p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.ToString();
                            return null;
                        }
                        var value = Prop("value", "id", "key");
                        var name = Prop("name", "text", "label") ?? value;
                        list.Add(new HiggsDataTemplate(value, value, name));
                    }
                }
                return list;
            }
            catch (JsonException)
            {
                return Enumerable.Empty<HiggsDataTemplate>();
            }
        }
    }
}