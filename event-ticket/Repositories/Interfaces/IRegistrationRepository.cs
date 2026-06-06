using event_ticket.Models.DTOs.Registrations;
using event_ticket.Models.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace event_ticket.Repositories.Interfaces
{
    public interface IRegistrationRepository
    {
        Task<int> AddRegistrationAsync(EventRegistration registration);
        Task<bool> IsUserRegisteredForEventAsync(int userId, int eventId);
        Task<int?> GetRegistrationIdAsync(int userId, int eventId);
        Task<EventRegistration?> GetRegistrationByIdAsync(int id);
        Task<bool> DeleteRegistrationAsync(int id);
        Task<IEnumerable<EventRegistration>> GetRegistrationsByEventIdAsync(int eventId);
        Task<(bool Success, string Message, int? RegistrationId, int? InvoiceId, string? InvoiceCode)> ProcessCheckoutAsync(
            int userId, 
            CheckoutRequest request,
            int? couponId, 
            decimal totalAmount, 
            decimal discountAmount, 
            decimal finalAmount);
        Task<string?> GetInvoiceStatusAsync(int invoiceId);
        Task<bool> UpdateRegistrationInfoAsync(int registrationId, int userId, UpdateRegistrationInfoDto dto);
    }
}
