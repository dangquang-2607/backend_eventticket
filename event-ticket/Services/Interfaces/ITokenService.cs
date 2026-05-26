using event_ticket.Models.DTOs.Registrations;

namespace event_ticket.Services.Interfaces
{
    public interface ITokenService
    {
        string GenerateEmailChangeToken(int userId, string newEmail);
        (int? userId, string? newEmail) ValidateEmailChangeToken(string token);
        string GenerateEventQrToken(QrCodeContentDto qrCodeContent);
        QrCodeContentDto? ValidateEventQrToken(string token);
    }
}
