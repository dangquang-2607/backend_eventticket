

namespace event_ticket.Services
{
    public interface ITokenService
    {
        string GenerateEmailChangeToken(int userId, string newEmail);
        (int? userId, string? newEmail) ValidateEmailChangeToken(string token);
    }
}