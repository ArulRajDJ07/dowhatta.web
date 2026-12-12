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

    /// <summary>Outcome of the latest license check.</summary>
    public enum LicenseStatus
    {
        /// <summary>No check has run yet.</summary>
        NotChecked,
        /// <summary>LicenseManagement:ValidateOnStartup is false.</summary>
        Disabled,
        /// <summary>No key configured; the app runs on the ProductSettings ids (development fallback).</summary>
        NotConfigured,
        /// <summary>The API accepted the key.</summary>
        Valid,
        /// <summary>The API rejected the key.</summary>
        Invalid,
        /// <summary>The API could not be reached and there is no earlier valid result to fall back on.</summary>
        Unreachable
    }

    /// <summary>
    /// What the app learned from the license. Registered as a singleton and refreshed by the periodic re-check;
    /// read it anywhere the organization, product or permission level is needed instead of reading ids from
    /// configuration.
    /// </summary>
    public class LicenseContext
    {
        public LicenseStatus Status { get; set; } = LicenseStatus.NotChecked;

        /// <summary>True once a key has been checked and the API said it is valid.</summary>
        public bool IsValidated => Status == LicenseStatus.Valid;

        /// <summary>True when the app must not serve pages: a configured key was rejected or never confirmed.</summary>
        public bool IsBlocked => Status is LicenseStatus.Invalid or LicenseStatus.Unreachable;

        public int OrganizationId { get; set; }
        public int ProductId { get; set; }
        public string? PermissionLevel { get; set; }
        public NavMenu? ProductNavigation { get; set; }

        /// <summary>When the API last confirmed the key.</summary>
        public DateTime? ValidatedAtUtc { get; set; }

        /// <summary>When the last check ran, whatever its outcome.</summary>
        public DateTime? LastCheckedUtc { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
