using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;

namespace DoWhatta.Web.Platform.Service.Models
{
    /// <summary>
    /// Mirrors the Platform API's LicenseValidationResponse
    /// (GET api/platform/licensemanagement/validate?key=...).
    /// </summary>
    public class LicenseValidationResponse
    {
        public bool IsValid { get; set; }
        public string ValidationMessage { get; set; } = string.Empty;
        public int? OrganizationId { get; set; }
        public int? ProductId { get; set; }
        public string? LicenseKey { get; set; }
        public NavMenu? ProductNavigation { get; set; }
        public string? PermissionLevel { get; set; }
    }

    /// <summary>
    /// What the app learned from the license at start-up. Registered as a singleton; read it anywhere the
    /// organization, product or permission level is needed instead of reading ids from configuration.
    /// </summary>
    public class LicenseContext
    {
        /// <summary>True once a key has been checked and the API said it is valid.</summary>
        public bool IsValidated { get; set; }
        public int OrganizationId { get; set; }
        public int ProductId { get; set; }
        public string? PermissionLevel { get; set; }
        public NavMenu? ProductNavigation { get; set; }
        public DateTime? ValidatedAtUtc { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
