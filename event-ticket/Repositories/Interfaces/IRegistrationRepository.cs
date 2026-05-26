using event_ticket.Models.Entities;

namespace event_ticket.Repositories.Interfaces
{
    public interface IRegistrationRepository
    {
        Task<int> AddRegistrationAsync(EventRegistration registration);
        Task<bool> IsUserRegisteredForEventAsync(int userId, int eventId);
        Task<EventRegistration?> GetRegistrationByIdAsync(int id);
        Task<bool> DeleteRegistrationAsync(int id);
        Task<IEnumerable<EventRegistration>> GetRegistrationsByEventIdAsync(int eventId);
    }
}
