namespace DoWhatta.Web.Platform.Service.Models
{
    public class LicenseValidationResponse
    {
        public bool IsValid { get; set; }
        public int OrganizationId { get; set; }
        public int ProductId { get; set; }
        public string ProductStatus { get; set; }
        public string LicenseKey { get; set; }
        public DateTime? LicenseExpiryDate { get; set; }
        public string ApplicationName { get; set; }
        public string ErrorMessage { get; set; }
    }
}
