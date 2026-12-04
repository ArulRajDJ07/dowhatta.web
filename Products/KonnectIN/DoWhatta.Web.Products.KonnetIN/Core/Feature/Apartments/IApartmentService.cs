using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.KonnetIN.Core.Feature.Apartments
{
    public interface IApartmentService
    {
        Task<Apartment?> GetApartmentByIdAsync(int id);
        Task<List<Apartment>> GetAllApartmentsAsync();
        Task<List<Apartment>> GetAvailableApartmentsAsync();
        Task<ApartmentEvent?> GetEventByIdAsync(int id);
        Task<List<ApartmentEvent>> GetAllEventsAsync();
        Task<List<string>> GetAvailableTimeSlotsAsync(int apartmentId, DateTime date);
        Task<BookingRequest> CreateBookingAsync(BookingRequest booking);
        Task<bool> ValidateBookingAsync(int apartmentId, DateTime date, string time);
    }
}
