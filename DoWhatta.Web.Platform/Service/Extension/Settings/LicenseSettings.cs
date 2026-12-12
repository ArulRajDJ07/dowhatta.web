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
    }
}
