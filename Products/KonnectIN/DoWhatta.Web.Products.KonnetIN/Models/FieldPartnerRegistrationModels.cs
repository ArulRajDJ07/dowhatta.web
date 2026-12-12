using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.KonnetIN.Models
{
    /// <summary>
    /// Represents the Field Partner registration data
    /// </summary>
    public class FieldPartnerRegistrationData
    {
        public string RegistrationId { get; set; }
        public string MobileNumber { get; set; }
        public string OTP { get; set; }
        public VehicleType SelectedVehicle { get; set; } = VehicleType.None;
        public string SelectedCity { get; set; }
        public string CustomCity { get; set; }
        public string PANCard { get; set; }
        public string PhotoPath { get; set; }
        public bool IsPANUploaded { get; set; }
        public bool IsPhotoUploaded { get; set; }
        public DateTime OTPSentTime { get; set; }
        public int OTPResendCount { get; set; }
    }

    /// <summary>
    /// Vehicle type options for Field Partner
    /// </summary>
    public enum VehicleType
    {
        None,
        Bike,
        ElectricBike,
        NoVehicle
    }

    /// <summary>
    /// Represents a vehicle option with details
    /// </summary>
    public class VehicleOption
    {
        public VehicleType Type { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string IconClass { get; set; }
        public bool RequiresDrivingLicense { get; set; }
        public bool IsEnabled { get; set; } = true;
    }

    /// <summary>
    /// Represents a city option
    /// </summary>
    public class CityOption
    {
        public string Name { get; set; }
        public bool IsCustomEntry { get; set; }
        public bool IsEnabled { get; set; } = true;
    }

    /// <summary>
    /// Document upload item
    /// </summary>
    public class DocumentUploadItem
    {
        public string DocumentType { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string IconClass { get; set; }
        public bool IsRequired { get; set; }
        public bool IsUploaded { get; set; }
        public string FilePath { get; set; }
        public bool RequiresDrivingLicense { get; set; }
    }
}
