using System;
using System.Collections.Generic;

namespace DoWhatta.Web.Products.KonnetIN.Core.Feature.Apartments
{
    public class Apartment
    {
        public int Id { get; set; }
        public int PagesSectionId { get; set; }
        public string ApartmentName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Pincode { get; set; } = string.Empty;
        public string ContactPerson { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public List<string> SupportedEventTypes { get; set; } = new();
        public List<string> AllowedPromotions { get; set; } = new();
        public List<string> AvailableAmenities { get; set; } = new();
        public bool IsBookingAdvanceRequired { get; set; }
        public decimal BookingCharges { get; set; }
        public int BookingWindowDays { get; set; }
        public TimeSpan NoiseRestrictionTime { get; set; }
        public int MaxVisitorsAllowed { get; set; }
        public string SecurityProtocols { get; set; } = string.Empty;
        public string FieldPartnerId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime ModifiedAt { get; set; }
        public string ModifiedBy { get; set; } = string.Empty;

        // Additional properties for display
        public string ImageUrl { get; set; } = string.Empty;
        public int TotalHouseholds { get; set; }
        public string Area { get; set; } = string.Empty;
        public string Status { get; set; } = "Available";
    }

    public class ApartmentEvent
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public int Duration { get; set; } // in hours
        public List<string> IncludedServices { get; set; } = new();
    }

    public class BookingRequest
    {
        public int Id { get; set; }
        public int ApartmentId { get; set; }
        public int EventId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public DateTime BookingDate { get; set; }
        public string BookingTime { get; set; } = string.Empty;
        public string CampaignNotes { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Confirmed, Cancelled
        public bool IsAdvancePaymentRequired { get; set; }
        public decimal AdvanceAmount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ModifiedAt { get; set; }
        public string ModifiedBy { get; set; } = string.Empty;

        // Related entities
        public Apartment? Apartment { get; set; }
        public ApartmentEvent? Event { get; set; }
    }
}
