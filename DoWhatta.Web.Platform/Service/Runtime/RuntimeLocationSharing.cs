using System.Text.Json;
using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// A product opts in to sharing the signed-in user's position by a page whose workflowJson says where to ask and where to
    /// send, e.g. <c>{"locationSharing":{"statusUrl":"/api/product/livelocation/me","reportUrl":"/api/product/livelocation/me","everySeconds":60}}</c>.
    /// The status call answers <c>{"sharing":bool,"onATask":bool}</c>; a position is sent only while both are true.
    /// Products without such a page never ask the device for its position.
    /// </summary>
    public sealed record RuntimeLocationSharing(string StatusUrl, string ReportUrl, int EverySeconds)
    {
        public const int MinSeconds = 30;

        public static RuntimeLocationSharing? From(PageDto? page)
        {
            if (page is null || string.IsNullOrWhiteSpace(page.WorkflowJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(page.WorkflowJson);
                if (!doc.RootElement.TryGetProperty("locationSharing", out var s) || s.ValueKind != JsonValueKind.Object) return null;
                var status = Text(s, "statusUrl");
                var report = Text(s, "reportUrl");
                if (status is null || report is null) return null;
                var every = s.TryGetProperty("everySeconds", out var e) && e.ValueKind == JsonValueKind.Number ? e.GetInt32() : 60;
                return new RuntimeLocationSharing(status.TrimStart('/'), report.TrimStart('/'), Math.Max(MinSeconds, every));
            }
            catch (JsonException) { return null; }
        }

        private static string? Text(JsonElement o, string name)
            => o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString() : null;
    }
}
