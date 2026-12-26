using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DoWhatta.Web.Platform.Service.Product;
using DoWhatta.Web.Platform.Service.ProductApi;
using Microsoft.Extensions.Logging;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Saves whose saveConfigJson says {"mode":"external","api":"platform"}: the onboarding steps before sign-in (send and
    /// verify the OTP). They go to the Platform API (the origin of DoWhattaAPISetting:BaseUrl) without a token, and only
    /// to its /api/platform/ paths.
    /// </summary>
    public interface IRuntimePlatformApi
    {
        Task<ProductApiResult<JsonElement>> SendAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken = default);
    }

    public sealed class RuntimePlatformApi : IRuntimePlatformApi
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private readonly IHttpClientFactory _factory;
        private readonly Uri? _origin;
        private readonly IProductContext _product;
        private readonly ILogger<RuntimePlatformApi> _logger;

        public RuntimePlatformApi(IHttpClientFactory factory, DoWhatta.Web.Platform.Service.Settings.DoWhattaAPISetting settings, IProductContext product, ILogger<RuntimePlatformApi> logger)
        {
            _factory = factory;
            _origin = Uri.TryCreate(settings?.BaseUrl, UriKind.Absolute, out var b) ? new Uri(b.GetLeftPart(UriPartial.Authority)) : null;
            _product = product;
            _logger = logger;
        }

        /// <summary>True for a path the platform saves may call: /api/platform/..., with no way out of it.</summary>
        public static bool IsAllowed(string path)
        {
            var p = "/" + path.Trim().TrimStart('/');
            return p.StartsWith("/api/platform/", StringComparison.OrdinalIgnoreCase) && !p.Contains("..") && !p.Contains("://") && !p.Contains('\\');
        }

        public async Task<ProductApiResult<JsonElement>> SendAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken = default)
        {
            if (_origin == null) return new(ProductApiStatus.NotConfigured);
            if (!IsAllowed(path)) return new(ProductApiStatus.Failed, default, null, new ApiProblem("Not allowed", "This page can only save to the platform's own API.", 400));
            var request = new HttpRequestMessage(method, new Uri(_origin, "/" + path.Trim().TrimStart('/')));
            if (_product.IsAvailable)
            {
                request.Headers.Add("X-Organization-Id", _product.OrganizationId.ToString());
                request.Headers.Add("X-Product-Id", _product.ProductId.ToString());
            }
            if (body != null) request.Content = JsonContent.Create(body, options: Json);
            try
            {
                using var response = await _factory.CreateClient().SendAsync(request, cancellationToken);
                var code = (int)response.StatusCode;
                if (response.IsSuccessStatusCode)
                {
                    var text = await response.Content.ReadAsStringAsync(cancellationToken);
                    if (string.IsNullOrWhiteSpace(text)) return new(ProductApiStatus.Ok, default, code);
                    using var doc = JsonDocument.Parse(text);
                    return new(ProductApiStatus.Ok, doc.RootElement.Clone(), code);
                }
                var problem = await ProductApiClient.ReadProblemAsync(response, cancellationToken);
                _logger.LogWarning("Platform API {Method} {Path} returned {Status}: {Title}", method, path, code, problem?.Title);
                return response.StatusCode switch
                {
                    // No token is sent here, so a 401 is the step's own answer ("The code is wrong."), never an ended session.
                    HttpStatusCode.Unauthorized => new(ProductApiStatus.Failed, default, code, problem),
                    HttpStatusCode.Forbidden => new(ProductApiStatus.Forbidden, default, code, problem),
                    HttpStatusCode.NotFound => new(ProductApiStatus.NotFound, default, code, problem),
                    _ => new(ProductApiStatus.Failed, default, code, problem),
                };
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Platform API {Method} {Path} unreachable", method, path);
                return new(ProductApiStatus.Unreachable);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return new(ProductApiStatus.Unreachable);
            }
            catch (JsonException)
            {
                return new(ProductApiStatus.Failed, default, null, new ApiProblem("Unreadable reply", null, null, Structured: false));
            }
        }
    }
}
