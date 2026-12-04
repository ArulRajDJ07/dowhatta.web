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
            if (field == null || string.IsNullOrWhiteSpace(field.DataLookupJson))
                return Enumerable.Empty<HiggsDataTemplate>();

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
    }
}