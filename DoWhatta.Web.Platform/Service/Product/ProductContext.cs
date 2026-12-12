using DoWhatta.Web.Platform.Service.Models;
using DoWhatta.Web.Platform.Service.Settings;

namespace DoWhatta.Web.Platform.Service.Product
{
    /// <summary>Where the current organization and product ids came from.</summary>
    public enum ProductContextSource
    {
        /// <summary>No usable ids: the license is blocked, or a key is required and none is configured.</summary>
        None,
        /// <summary>The license key, confirmed by the Platform API.</summary>
        License,
        /// <summary>ProductSettings in configuration (development fallback when no key is configured).</summary>
        Configuration
    }

    /// <summary>
    /// The one place that says which organization and product this app runs as. Read it instead of
    /// ProductSettings or hard-coded ids: changing the license key alone then switches the whole app to
    /// another organization's product.
    /// </summary>
    public interface IProductContext
    {
        int OrganizationId { get; }
        int ProductId { get; }

        /// <summary>Product code used to pick the product module (today ProductSettings:ProductVariant, e.g. KonnetIn).</summary>
        string ProductCode { get; }

        /// <summary>Display name (today ProductSettings:Title).</summary>
        string ProductName { get; }

        ProductContextSource Source { get; }

        /// <summary>True when OrganizationId and ProductId can be used.</summary>
        bool IsAvailable { get; }
    }

    /// <summary>
    /// Singleton. Reads the live LicenseContext on every call, so a background license re-check takes effect
    /// without a restart.
    /// </summary>
    public class ProductContext(LicenseContext license, ProductSettings settings, LicenseSettings licenseSettings) : IProductContext
    {
        public ProductContextSource Source =>
            license.Status == LicenseStatus.Valid
                ? ProductContextSource.License
                : (license.Status is LicenseStatus.NotConfigured or LicenseStatus.Disabled) && !licenseSettings.RequireKey
                    ? ProductContextSource.Configuration
                    : ProductContextSource.None;

        public int OrganizationId => Source switch
        {
            ProductContextSource.License => license.OrganizationId,
            ProductContextSource.Configuration => settings.OrganizationId,
            _ => 0
        };

        public int ProductId => Source switch
        {
            ProductContextSource.License => license.ProductId,
            ProductContextSource.Configuration => settings.ProductId,
            _ => 0
        };

        public string ProductCode => settings.ProductVariant ?? string.Empty;

        public string ProductName => settings.Title ?? string.Empty;

        public bool IsAvailable => Source != ProductContextSource.None && OrganizationId > 0 && ProductId > 0;
    }
}
