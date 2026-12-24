using System.Globalization;
using System.Text.Json;
using DoWhatta.Web.Platform.Service.ProductApi;
using Higgs.Blazor.Common;
using Microsoft.AspNetCore.Components.Forms;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// File fields upload to the Product API (POST api/product/files) as soon as a file is chosen; the field keeps the
    /// returned fileId, which the page saves like any other value. The server takes .jpg, .jpeg, .png and .pdf up to
    /// 5 MB; a field can narrow that in validationRulesJson: {"accept":".pdf","maxSizeMb":2}. Checked here first, so
    /// the user hears straight away and nothing too big is sent.
    /// </summary>
    public sealed class RuntimeFileUploader : IHiggsFileUploader
    {
        public const long ServerMaxBytes = 5 * 1024 * 1024;

        private static readonly Dictionary<string, string> TypeByExtension = new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png", [".pdf"] = "application/pdf",
        };

        private readonly IProductApiClient _api;

        public RuntimeFileUploader(IProductApiClient api) => _api = api;

        public string AcceptFor(HiggsField field) => string.Join(",", Limits(field).Extensions);

        /// <summary>True when validationRulesJson says {"multiple":true}: the field keeps several ids, comma-separated.</summary>
        public bool AllowsMultiple(HiggsField field) => Rule(field, "multiple")?.ToLowerInvariant() is "true" or "1";

        /// <summary>{"maxFiles":10} in validationRulesJson; 10 (the most the server takes for apartment photos) when missing.</summary>
        public int MaxFiles(HiggsField field) => !AllowsMultiple(field) ? 1 : int.TryParse(Rule(field, "maxFiles"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n > 0 ? Math.Min(n, 50) : 10;

        /// <summary>The entity the file belongs to ({"entity":"Apartments"}), sent with the upload so the server knows what it is for.</summary>
        public static string? EntityOf(HiggsField field) => Rule(field, "entity");

        private static string? Rule(HiggsField field, string name)
        {
            if (string.IsNullOrWhiteSpace(field.ValidationRulesJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(field.ValidationRulesJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
                foreach (var p in doc.RootElement.EnumerateObject())
                    if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                        return p.Value.ValueKind switch { JsonValueKind.True => "true", JsonValueKind.False => "false", JsonValueKind.String => p.Value.GetString()?.Trim(), JsonValueKind.Number => p.Value.GetRawText(), _ => null };
            }
            catch (JsonException) { }
            return null;
        }

        public async Task<HiggsUploadResult> UploadAsync(HiggsField field, IBrowserFile file, CancellationToken cancellationToken = default)
        {
            var (extensions, maxBytes) = Limits(field);
            var ext = Path.GetExtension(file.Name ?? "");
            if (!extensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
                return HiggsUploadResult.Failed($"Choose a {Readable(extensions)} file.");
            if (file.Size <= 0) return HiggsUploadResult.Failed("That file is empty.");
            if (file.Size > maxBytes) return HiggsUploadResult.Failed($"Choose a file of {Mb(maxBytes)} MB or less.");

            byte[] bytes;
            try
            {
                await using var stream = file.OpenReadStream(maxBytes, cancellationToken);
                using var buffer = new MemoryStream();
                await stream.CopyToAsync(buffer, cancellationToken);
                bytes = buffer.ToArray();
            }
            catch (IOException)
            {
                return HiggsUploadResult.Failed("We couldn't read that file. Please choose it again.");
            }

            var upload = new ProductApiUpload(bytes, Path.GetFileName(file.Name)!, TypeByExtension[ext], Entity: EntityOf(field), Field: Key(field));
            var result = await _api.SendAsync<ProductApiUploadedFile>(HttpMethod.Post, "api/product/files", upload, cancellationToken);
            return result.Succeeded && !string.IsNullOrWhiteSpace(result.Value?.FileId)
                ? new HiggsUploadResult(result.Value!.FileId, null)
                : HiggsUploadResult.Failed(result.Message ?? "The upload failed. Please try again.");
        }

        /// <summary>The field's allowed extensions and size: the server's, narrowed by "accept" and "maxSizeMb".</summary>
        public static (IReadOnlyList<string> Extensions, long MaxBytes) Limits(HiggsField field)
        {
            IReadOnlyList<string> extensions = TypeByExtension.Keys.ToList();
            var maxBytes = ServerMaxBytes;
            if (string.IsNullOrWhiteSpace(field.ValidationRulesJson)) return (extensions, maxBytes);
            try
            {
                using var doc = JsonDocument.Parse(field.ValidationRulesJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return (extensions, maxBytes);
                foreach (var p in doc.RootElement.EnumerateObject())
                {
                    if (p.Name.Equals("accept", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.String)
                    {
                        var wanted = p.Value.GetString()!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Select(e => e.StartsWith('.') ? e : "." + e)
                            .SelectMany(e => e.Equals(".jpg", StringComparison.OrdinalIgnoreCase) || e.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) ? new[] { ".jpg", ".jpeg" } : new[] { e })
                            .Where(TypeByExtension.ContainsKey)
                            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                        if (wanted.Count > 0) extensions = wanted;      // types the server won't take are dropped
                    }
                    else if (p.Name.Equals("maxSizeMb", StringComparison.OrdinalIgnoreCase)
                             && (p.Value.ValueKind == JsonValueKind.Number ? p.Value.GetDecimal()
                                 : decimal.TryParse(p.Value.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0) is var mb and > 0)
                        maxBytes = Math.Min(ServerMaxBytes, (long)(mb * 1024 * 1024));
                }
            }
            catch (JsonException) { }
            catch (InvalidOperationException) { }
            return (extensions, maxBytes);
        }

        private static string Key(HiggsField f) => string.IsNullOrWhiteSpace(f.EntityFieldName) ? f.FieldName : f.EntityFieldName;

        private static string Mb(long bytes) => (bytes / 1024m / 1024m).ToString("0.#", CultureInfo.InvariantCulture);

        // ".jpg, .png or .pdf" → "JPG, PNG or PDF"
        private static string Readable(IReadOnlyList<string> extensions)
        {
            var names = extensions.Select(e => e.TrimStart('.').ToUpperInvariant()).Where(n => n != "JPEG").Distinct().ToList();
            return names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " or " + names[^1];
        }
    }
}
