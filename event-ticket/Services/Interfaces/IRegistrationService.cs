using System.Threading.Tasks;
using event_ticket.Models.DTOs.Registrations;

namespace event_ticket.Services.Interfaces
{
    public interface IRegistrationService
    {
        Task<(bool Success, string Message, int? RegistrationId)> RegisterUserForEventAsync(int userId, string userEmail, int eventId);
        Task<bool> CancelRegistrationAsync(int registrationId, int userId);
        Task<CheckoutResponse> CheckoutAsync(int userId, string userEmail, CheckoutRequest request);
        Task<string?> GetInvoiceStatusAsync(int invoiceId);
        Task<bool> IsUserRegisteredForEventAsync(int userId, int eventId);
        Task<int?> GetRegistrationIdAsync(int userId, int eventId);
        Task<bool> UpdateRegistrationInfoAsync(int registrationId, int userId, UpdateRegistrationInfoDto dto);
    }
}
