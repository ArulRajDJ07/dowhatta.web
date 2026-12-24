using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DoWhatta.Web.Platform.Service.Product;
using Higgs.Blazor.Foundation.Authentication.Token;
using Higgs.Blazor.Foundation.Session.Context;
using Microsoft.Extensions.Logging;

namespace DoWhatta.Web.Platform.Service.ProductApi
{
    public enum ProductApiStatus
    {
        Ok,
        /// <summary>DoWhattaRuntime:ProductApiBaseUrl isn't set.</summary>
        NotConfigured,
        /// <summary>No licensed organization/product to call for.</summary>
        NoProduct,
        /// <summary>Nobody is signed in, or the token was rejected (401).</summary>
        Unauthorized,
        /// <summary>Signed in, but not allowed (403).</summary>
        Forbidden,
        NotFound,
        /// <summary>The API answered with another error (400, 409, 500, ...). See Problem.</summary>
        Failed,
        /// <summary>The API couldn't be reached or timed out.</summary>
        Unreachable
    }

    /// <summary>The "title"/"detail" of an RFC 7807 ProblemDetails body, when the API sent one.</summary>
    /// <summary>
    /// The API's error. Structured: it came as ProblemDetails JSON (meant for clients); false for a plain-text body
    /// such as an exception page, whose first line is kept for logs only.
    /// </summary>
    /// <param name="Errors">A 400's field errors ("errors": {"Title": ["..."]}), keyed as the server sent them.</param>
    public sealed record ApiProblem(string? Title, string? Detail, int? Status, bool Structured = true, IReadOnlyDictionary<string, string[]>? Errors = null)
    {
        /// <summary>"errors": {"Title": ["Required"], "Amount": "Too big"} as in ASP.NET validation problems; null when there are none.</summary>
        public static IReadOnlyDictionary<string, string[]>? FieldErrors(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("errors", out var errors) || errors.ValueKind != JsonValueKind.Object) return null;
            var map = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in errors.EnumerateObject())
            {
                var messages = p.Value.ValueKind switch
                {
                    JsonValueKind.Array => p.Value.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()!).ToArray(),
                    JsonValueKind.String => new[] { p.Value.GetString()! },
                    _ => Array.Empty<string>(),
                };
                if (messages.Length > 0) map[p.Name] = messages;
            }
            return map.Count > 0 ? map : null;
        }
    }

    public sealed record ProductApiResult<T>(ProductApiStatus Status, T? Value = default, int? StatusCode = null, ApiProblem? Problem = null)
    {
        public bool Succeeded => Status == ProductApiStatus.Ok;

        /// <summary>A short message for the user; null on success.</summary>
        public string? Message => Status switch
        {
            ProductApiStatus.Ok => null,
            ProductApiStatus.Unauthorized => "Your session has ended. Please sign in again.",
            ProductApiStatus.Forbidden => "You don't have access to this.",
            ProductApiStatus.NotFound => "That wasn't found.",
            ProductApiStatus.Unreachable => "We couldn't reach the server. Check your connection and try again.",
            ProductApiStatus.NotConfigured => "The app's API address isn't configured.",
            ProductApiStatus.NoProduct => "No licensed product is set up for this app.",
            // Server faults and unstructured bodies (stack traces) are never shown to the user.
            _ when StatusCode >= 500 || Problem is not { Structured: true } => "Something went wrong on our side. Please try again.",
            _ => Problem?.Detail ?? Problem?.Title ?? "Something went wrong. Please try again."
        };
    }

    /// <summary>
    /// A file to send as multipart/form-data ("file", plus optional "entity" and "field"): pass it as the body of
    /// SendAsync. It is rebuilt for each try, so a retry after a token refresh sends the file again.
    /// </summary>
    public sealed record ProductApiUpload(byte[] Content, string FileName, string ContentType, string? Entity = null, string? Field = null);

    /// <summary>A file read back with GET api/product/files/{id}: ask for it with GetAsync&lt;ProductApiFileContent&gt;.</summary>
    public sealed record ProductApiFileContent(byte[] Content, string ContentType);

    /// <summary>What POST api/product/files returns.</summary>
    public sealed record ProductApiUploadedFile(string FileId, string Name, string ContentType, long Size, string Url);

    public interface IProductApiClient
    {
        bool IsConfigured { get; }

        /// <summary>GET a Product API path (relative, e.g. "api/product/runtime/context?..."). Never throws.</summary>
        Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default);

        /// <summary>GET an anonymous Product API path (no sign-in needed, no token sent), e.g. the public snapshot. Never throws.</summary>
        Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default);

        /// <summary>POST/PUT/DELETE with a JSON body. Never throws.</summary>
        Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default);

        /// <summary>Adds organizationId and productId to a path's query when it doesn't have them.</summary>
        string WithProduct(string path);
    }

    /// <summary>
    /// The one client for the Product API. Every call carries the signed-in user's token, the organization and
    /// product (X-Organization-Id / X-Product-Id headers; organizationId/productId in the query via WithProduct),
    /// and a correlation id (CorrelationIdHandler); errors come back as a ProductApiResult with the API's
    /// ProblemDetails instead of exceptions or silent nulls.
    /// Scoped (one per circuit), because the token lives in the circuit's context: an IHttpClientFactory
    /// DelegatingHandler runs in its own DI scope and can't see it, so the per-user headers are set here.
    /// </summary>
    public class ProductApiClient : IProductApiClient
    {
        public const string HttpClientName = "ProductApi";
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private readonly IHttpClientFactory _factory;
        private readonly IDoWhattaContextService _appContext;
        private readonly IProductContext _product;
        private readonly ISessionTokenRefresher _refresher;
        private readonly ILogger<ProductApiClient> _logger;

        public ProductApiClient(IHttpClientFactory factory, IDoWhattaContextService appContext, IProductContext product,
            ISessionTokenRefresher refresher, ILogger<ProductApiClient> logger)
        {
            _factory = factory;
            _appContext = appContext;
            _product = product;
            _refresher = refresher;
            _logger = logger;
        }

        public bool IsConfigured => _factory.CreateClient(HttpClientName).BaseAddress != null;

        public string WithProduct(string path)
        {
            if (path.Contains("organizationId=", StringComparison.OrdinalIgnoreCase)) return path;
            var sep = path.Contains('?') ? "&" : "?";
            return $"{path}{sep}organizationId={_product.OrganizationId}&productId={_product.ProductId}";
        }

        public Task<ProductApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
            => SendAsync<T>(HttpMethod.Get, path, null, cancellationToken);

        public Task<ProductApiResult<TResponse>> SendAsync<TResponse>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default)
            => SendCoreAsync<TResponse>(method, path, body, anonymous: false, cancellationToken);

        public Task<ProductApiResult<T>> GetPublicAsync<T>(string path, CancellationToken cancellationToken = default)
            => SendCoreAsync<T>(HttpMethod.Get, path, null, anonymous: true, cancellationToken);

        private async Task<ProductApiResult<TResponse>> SendCoreAsync<TResponse>(HttpMethod method, string path, object? body, bool anonymous, CancellationToken cancellationToken)
        {
            var http = _factory.CreateClient(HttpClientName);
            if (http.BaseAddress == null) return new(ProductApiStatus.NotConfigured);
            if (!_product.IsAvailable)
            {
                _logger.LogWarning("Product API call {Path} skipped: no licensed organization/product ({Source}).", path, _product.Source);
                return new(ProductApiStatus.NoProduct);
            }

            string? token = null;
            if (!anonymous)
            {
                token = _appContext.Current?.Token;
                if (string.IsNullOrWhiteSpace(token))
                {
                    // A new circuit (page reload, new tab) hasn't read the stored sign-in yet.
                    try { await _appContext.InitializeAsync(); }
                    catch (InvalidOperationException) { /* prerendering: browser storage isn't reachable yet */ }
                    token = _appContext.Current?.Token;
                }
                if (string.IsNullOrWhiteSpace(token)) return new(ProductApiStatus.Unauthorized);
            }

            try
            {
                // Refresh a little before the token expires, so the call doesn't fail first.
                if (token != null && _refresher.IsExpiringSoon(token, _refresher.RefreshMargin) && await _refresher.RefreshAsync(token, rejected: false, cancellationToken))
                    token = _appContext.Current?.Token ?? token;

                var response = await SendOnceAsync(http, method, path, body, token, cancellationToken);
                if (token != null && response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    // The token expired or was revoked mid-session: refresh once and repeat the same call,
                    // so what the user was doing isn't lost. A failed refresh raises SessionExpired.
                    if (await _refresher.RefreshAsync(token, rejected: true, cancellationToken) && _appContext.Current?.Token is { Length: > 0 } fresh)
                    {
                        response.Dispose();
                        response = await SendOnceAsync(http, method, path, body, fresh, cancellationToken);
                    }
                }

                using var _ = response;
                var code = (int)response.StatusCode;
                if (response.IsSuccessStatusCode)
                {
                    if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
                        return new(ProductApiStatus.Ok, default, code);
                    if (typeof(TResponse) == typeof(ProductApiFileContent))
                    {
                        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                        return new(ProductApiStatus.Ok, (TResponse)(object)new ProductApiFileContent(bytes, response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream"), code);
                    }
                    var value = await response.Content.ReadFromJsonAsync<TResponse>(Json, cancellationToken);
                    return new(ProductApiStatus.Ok, value, code);
                }

                var problem = await ReadProblemAsync(response, cancellationToken);
                _logger.LogWarning("Product API {Method} {Path} returned {Status}: {Title}", method, path, code, problem?.Title);
                switch (response.StatusCode)
                {
                    case HttpStatusCode.Unauthorized:
                        return new(ProductApiStatus.Unauthorized, default, code, problem);
                    case HttpStatusCode.Forbidden:
                        return new(ProductApiStatus.Forbidden, default, code, problem);
                    case HttpStatusCode.NotFound:
                        return new(ProductApiStatus.NotFound, default, code, problem);
                    default:
                        return new(ProductApiStatus.Failed, default, code, problem);
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Product API {Method} {Path} unreachable", method, path);
                return new(ProductApiStatus.Unreachable);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Product API {Method} {Path} timed out", method, path);
                return new(ProductApiStatus.Unreachable);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Product API {Method} {Path} sent a body that isn't the expected JSON", method, path);
                return new(ProductApiStatus.Failed);
            }
        }

        private Task<HttpResponseMessage> SendOnceAsync(HttpClient http, HttpMethod method, string path, object? body, string? token, CancellationToken ct)
        {
            var request = new HttpRequestMessage(method, path.TrimStart('/'));
            if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Add("X-Organization-Id", _product.OrganizationId.ToString());
            request.Headers.Add("X-Product-Id", _product.ProductId.ToString());
            if (body is ProductApiUpload upload)
            {
                var form = new MultipartFormDataContent();
                var file = new ByteArrayContent(upload.Content);
                file.Headers.ContentType = new MediaTypeHeaderValue(upload.ContentType);
                form.Add(file, "file", upload.FileName);
                if (!string.IsNullOrWhiteSpace(upload.Entity)) form.Add(new StringContent(upload.Entity), "entity");
                if (!string.IsNullOrWhiteSpace(upload.Field)) form.Add(new StringContent(upload.Field), "field");
                request.Content = form;
            }
            else if (body != null) request.Content = JsonContent.Create(body, options: Json);
            return http.SendAsync(request, ct);
        }

        internal static async Task<ApiProblem?> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
        {
            try
            {
                var text = await response.Content.ReadAsStringAsync(ct);
                if (string.IsNullOrWhiteSpace(text)) return null;
                try
                {
                    using var doc = JsonDocument.Parse(text);
                    if (doc.RootElement.ValueKind != JsonValueKind.Object) return PlainText(text, response);
                    string? Str(string name) => doc.RootElement.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
                    return new ApiProblem(Str("title") ?? Str("message"), Str("detail"), (int)response.StatusCode, Errors: ApiProblem.FieldErrors(doc.RootElement));
                }
                catch (JsonException)
                {
                    // e.g. a plain-text exception page: keep its first line (exception type and message) for logs
                    // and for recognising known failures; it is never shown to the user.
                    return PlainText(text, response);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return null;
            }

            static ApiProblem PlainText(string text, HttpResponseMessage response)
            {
                var first = text.Split('\n', 2)[0].Trim();
                return new ApiProblem(first.Length > 300 ? first[..300] : first, null, (int)response.StatusCode, Structured: false);
            }
        }
    }

    /// <summary>Adds an X-Correlation-Id to every Product API request (stateless, so safe as a DelegatingHandler).</summary>
    public class CorrelationIdHandler : DelegatingHandler
    {
        public const string Header = "X-Correlation-Id";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (!request.Headers.Contains(Header))
                request.Headers.Add(Header, System.Diagnostics.Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N"));
            return base.SendAsync(request, cancellationToken);
        }
    }
}
