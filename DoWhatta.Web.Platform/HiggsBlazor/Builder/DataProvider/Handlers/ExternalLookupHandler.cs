using Higgs.Blazor.Builder;
using Higgs.Blazor.Common;
using DoWhatta.Web.Platform.Service.Entitlement;
using Newtonsoft.Json.Linq;

namespace DoWhatta.Web.Platform.HiggsBlazor.Builder.DataProvider
{
    public class ExternalLookupHandler : IHiggsDataLookupHandler
    {
        private readonly IEntitlementService _entitlementService;

        public ExternalLookupHandler(
            IEntitlementService entitlementService)
        {
            _entitlementService = entitlementService;
        }

        public bool CanHandle(DataLookupDefinition lookup)
            => lookup.Mode?.Equals("External", StringComparison.OrdinalIgnoreCase) == true
               || lookup.Mode?.Equals("Entitlement", StringComparison.OrdinalIgnoreCase) == true;

        public async Task<IEnumerable<HiggsDataTemplate>> HandleAsync(
            HiggsField field,
            DataLookupDefinition lookup,
            string? search = null)
        {
            if (string.IsNullOrWhiteSpace(lookup.Url))
                return Enumerable.Empty<HiggsDataTemplate>();

            var url = lookup.Url;

            if (lookup.Parameters != null && lookup.Parameters.Any())
            {
                foreach (var p in lookup.Parameters)
                {
                    url = url.Replace($"{{{p.Key}}}", p.Value?.ToString());
                }
            }

            var rows = await _entitlementService.GetWorkflowAsync(url);
            if (rows == null || rows.Count == 0)
                return Enumerable.Empty<HiggsDataTemplate>();

            return rows.Select(row =>
            {
                var key = GetValueIgnoreCase(row, lookup.KeyField!);
                var value = GetValueIgnoreCase(row, lookup.ValueField!);
                var display = GetValueIgnoreCase(row, lookup.DisplayField!);

                return new HiggsDataTemplate
                {
                    Key = key?.ToString(),
                    Value = value?.ToString(),
                    Name = display?.ToString() ?? value?.ToString()
                };
            });
        }

        private static object? GetValueIgnoreCase(
    Dictionary<string, object> row,
    string fieldName)
        {
            if (row.TryGetValue(fieldName, out var exact))
                return exact;

            var match = row.FirstOrDefault(
                x => x.Key.Equals(fieldName, StringComparison.OrdinalIgnoreCase));

            return match.Equals(default(KeyValuePair<string, object>))
                ? null
                : match.Value;
        }
    }
}
