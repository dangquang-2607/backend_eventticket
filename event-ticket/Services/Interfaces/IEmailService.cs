using event_ticket.Models.DTOs.Registrations;
using event_ticket.Models.Entities;

namespace event_ticket.Services.Interfaces
{
    public interface IEmailService
    {
        Task<bool> SendEventRegistrationEmailAsync(string recipientEmail, Event eventDetails, QrCodeContentDto qrCodeContent);
        Task<bool> SendEmailChangeConfirmation(string currentEmail, string newEmail, string token);
    }
}
