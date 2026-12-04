
using System.Text.Json;

namespace DoWhatta.Web.Platform.Service.Extension
{
    public static class JsonExtensions
    {
        private static readonly JsonSerializerOptions _options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public static string ToJson(this object obj)
        {
            return JsonSerializer.Serialize(obj, _options);
        }
    }
}
