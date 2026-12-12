using System.Net.Http.Json;
using System.Text.Json;
using DoWhatta.Web.Platform.Service.Models;
using DoWhatta.Web.Platform.Service.Settings;

namespace DoWhatta.Web.Platform.Service.Entitlement
{
    /// <summary>
    /// Calls the Platform API's anonymous license endpoint. It uses a plain HttpClient on purpose:
    /// the shared IHttpServiceClient needs a signed-in user, and the license is checked before anyone signs in.
    /// </summary>
    public interface ILicenseClient
    {
        Task<LicenseValidationResponse> ValidateAsync(string licenseKey, CancellationToken cancellationToken = default);
    }

    public class LicenseClient(HttpClient httpClient, LicenseSettings licenseSettings, DoWhattaAPISetting apiSettings)
        : ILicenseClient
    {
        internal const string ValidatePath = "licensemanagement/validate?key={0}";

        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        public async Task<LicenseValidationResponse> ValidateAsync(string licenseKey, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(licenseKey))
                return Invalid("License key is empty.");

            var baseUrl = string.IsNullOrWhiteSpace(licenseSettings.ApiBaseUrl)
                ? apiSettings.BaseUrl
                : licenseSettings.ApiBaseUrl;

            if (string.IsNullOrWhiteSpace(baseUrl))
                return Invalid("No Platform API address configured (LicenseManagement:ApiBaseUrl or DoWhattaAPISetting:BaseUrl).");

            if (!baseUrl.EndsWith('/'))
                baseUrl += "/";

            var url = baseUrl + string.Format(ValidatePath, Uri.EscapeDataString(licenseKey.Trim()));

            using var response = await httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return Invalid($"License endpoint returned {(int)response.StatusCode} {response.ReasonPhrase}.");

            var result = await response.Content.ReadFromJsonAsync<LicenseValidationResponse>(JsonOptions, cancellationToken);
            return result ?? Invalid("License endpoint returned an empty response.");
        }

        private static LicenseValidationResponse Invalid(string message) =>
            new() { IsValid = false, ValidationMessage = message };
    }
}
