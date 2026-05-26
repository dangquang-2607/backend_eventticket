namespace event_ticket.Services.Interfaces
{
    public interface IRegistrationService
    {
        Task<(bool Success, string Message, int? RegistrationId)> RegisterUserForEventAsync(int userId, string userEmail, int eventId);
        Task<bool> CancelRegistrationAsync(int registrationId, int userId);
    }
}
