namespace DoWhatta.Web.Platform.Service.Settings
{
    /// <summary>
    /// License settings, bound from the "LicenseManagement" section. The section and key names match the
    /// appsettings snippet that the Platform API returns from POST api/platform/licensemanagement/generate.
    /// Keep the key out of committed appsettings: use user secrets in development and Key Vault or an
    /// environment variable (LicenseManagement__LicenseKey) on servers.
    /// </summary>
    public class LicenseSettings
    {
        public const string SectionName = "LicenseManagement";

        /// <summary>Signed license key issued by the Platform API. It encodes the organization and product.</summary>
        public string? LicenseKey { get; set; }

        /// <summary>Informational only; the API decides which product the key belongs to.</summary>
        public string? ProductName { get; set; }

        /// <summary>Validate the key when the app starts. Default true.</summary>
        public bool ValidateOnStartup { get; set; } = true;

        /// <summary>
        /// Platform API base address ending in "api/platform/". Leave empty to use DoWhattaAPISetting:BaseUrl.
        /// </summary>
        public string? ApiBaseUrl { get; set; }

        /// <summary>Hours between re-checks while the license is valid. Default 24.</summary>
        public double RecheckHours { get; set; } = 24;

        /// <summary>Minutes between retries while the API can't be reached. Default 5.</summary>
        public double RetryMinutes { get; set; } = 5;

        /// <summary>
        /// When true, running without a key is treated as a license problem instead of falling back to the
        /// ProductSettings ids. Default false so existing deployments keep working; turn it on outside
        /// development once every environment has its key.
        /// </summary>
        public bool RequireKey { get; set; }
    }
}
