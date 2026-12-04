using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.KonnetIN.Core.Feature.Apartments
{
    public class ApartmentService : IApartmentService
    {
        // Sample data - Replace with actual database calls
        private static List<Apartment> _apartments = new()
        {
            new Apartment
            {
                Id = 1,
                ApartmentName = "Sunshine Heights",
                Address = "120 Park Avenue",
                City = "Andheri West",
                Pincode = "400058",
                ContactPerson = "Ramesh Kumar",
                ContactNumber = "+91 98765 43210",
                TotalHouseholds = 120,
                Area = "Andheri West",
                ImageUrl = "https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?w=600",
                Status = "Available",
                SupportedEventTypes = new() { "Banner Installation", "Flyer Distribution", "Booth Setup" },
                AllowedPromotions = new() { "Brand Activation", "Product Launch", "Community Events" },
                AvailableAmenities = new() { "Parking", "Common Area", "Notice Board" },
                IsBookingAdvanceRequired = true,
                BookingCharges = 15000,
                BookingWindowDays = 30,
                MaxVisitorsAllowed = 5,
                SecurityProtocols = "ID verification required",
                CreatedAt = DateTime.Now.AddMonths(-6),
                ModifiedAt = DateTime.Now
            },
            new Apartment
            {
                Id = 2,
                ApartmentName = "Green Valley Residency",
                Address = "85 Garden Street",
                City = "Goregaon",
                Pincode = "400063",
                ContactPerson = "Priya Sharma",
                ContactNumber = "+91 98765 43211",
                TotalHouseholds = 85,
                Area = "Goregaon",
                ImageUrl = "https://images.unsplash.com/photo-1512917774080-9991f1c4c750?w=600",
                Status = "Few Slots",
                SupportedEventTypes = new() { "Banner Installation", "Product Sampling" },
                AllowedPromotions = new() { "Weekend Events", "Festival Promotions" },
                AvailableAmenities = new() { "Parking", "Recreation Area" },
                IsBookingAdvanceRequired = false,
                BookingCharges = 12000,
                BookingWindowDays = 15,
                MaxVisitorsAllowed = 3,
                CreatedAt = DateTime.Now.AddMonths(-3),
                ModifiedAt = DateTime.Now
            },
            new Apartment
            {
                Id = 3,
                ApartmentName = "Royal Apartments",
                Address = "200 King Road",
                City = "Bandra",
                Pincode = "400050",
                ContactPerson = "Suresh Patel",
                ContactNumber = "+91 98765 43212",
                TotalHouseholds = 200,
                Area = "Bandra",
                ImageUrl = "https://images.unsplash.com/photo-1460317442991-0ec209397118?w=600",
                Status = "Available",
                SupportedEventTypes = new() { "Banner Installation", "Flyer Distribution", "Brand Activation", "Sampling" },
                AllowedPromotions = new() { "All Types" },
                AvailableAmenities = new() { "Parking", "Common Area", "Notice Board", "Event Space" },
                IsBookingAdvanceRequired = true,
                BookingCharges = 20000,
                BookingWindowDays = 45,
                MaxVisitorsAllowed = 10,
                SecurityProtocols = "ID verification and prior approval required",
                CreatedAt = DateTime.Now.AddMonths(-12),
                ModifiedAt = DateTime.Now
            }
        };

        private static List<ApartmentEvent> _events = new()
        {
            new ApartmentEvent
            {
                Id = 1,
                Name = "Summer Sale Promotion",
                Type = "Banner + Flyer Campaign",
                Description = "Complete promotional package including banner installation and flyer distribution",
                Price = 15000,
                Duration = 4,
                ImageUrl = "https://images.unsplash.com/photo-1556740758-90de374c12ad?w=200",
                IncludedServices = new() { "Banner Design", "Banner Installation", "1000 Flyers", "Distribution Team" }
            },
            new ApartmentEvent
            {
                Id = 2,
                Name = "Product Launch Event",
                Type = "Booth Setup + Sampling",
                Description = "Full event setup with product sampling booth",
                Price = 25000,
                Duration = 6,
                ImageUrl = "https://images.unsplash.com/photo-1540575467063-178a50c2df87?w=200",
                IncludedServices = new() { "Booth Setup", "Product Display", "Sampling Team", "Branded Materials" }
            },
            new ApartmentEvent
            {
                Id = 3,
                Name = "Banner Installation",
                Type = "Static Display",
                Description = "Professional banner installation at prime locations",
                Price = 8000,
                Duration = 2,
                ImageUrl = "https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=200",
                IncludedServices = new() { "Banner Design", "Printing", "Installation", "Removal after duration" }
            }
        };

        public Task<Apartment?> GetApartmentByIdAsync(int id)
        {
            var apartment = _apartments.FirstOrDefault(a => a.Id == id);
            return Task.FromResult(apartment);
        }

        public Task<List<Apartment>> GetAllApartmentsAsync()
        {
            return Task.FromResult(_apartments);
        }

        public Task<List<Apartment>> GetAvailableApartmentsAsync()
        {
            return Task.FromResult(_apartments.Where(a => a.Status == "Available" || a.Status == "Few Slots").ToList());
        }

        public Task<ApartmentEvent?> GetEventByIdAsync(int id)
        {
            var apartmentEvent = _events.FirstOrDefault(e => e.Id == id);
            return Task.FromResult(apartmentEvent);
        }

        public Task<List<ApartmentEvent>> GetAllEventsAsync()
        {
            return Task.FromResult(_events);
        }

        public Task<List<string>> GetAvailableTimeSlotsAsync(int apartmentId, DateTime date)
        {
            // Mock available time slots
            var timeSlots = new List<string>
            {
                "10:00 AM",
                "12:00 PM",
                "3:00 PM",
                "5:00 PM",
                "7:00 PM"
            };

            return Task.FromResult(timeSlots);
        }

        public Task<BookingRequest> CreateBookingAsync(BookingRequest booking)
        {
            booking.Id = new Random().Next(1000, 9999);
            booking.Status = "Pending";
            booking.CreatedAt = DateTime.Now;
            booking.ModifiedAt = DateTime.Now;

            // Calculate advance payment if required
            if (booking.IsAdvancePaymentRequired)
            {
                booking.AdvanceAmount = booking.TotalAmount * 0.3m; // 30% advance
            }

            return Task.FromResult(booking);
        }

        public Task<bool> ValidateBookingAsync(int apartmentId, DateTime date, string time)
        {
            // Mock validation logic
            // Check if the slot is available
            return Task.FromResult(true);
        }
    }
}
