using event_ticket.Models.Entities;


namespace event_ticket.Repositories
{
    public interface IRegistrationRepository
    {
        Task<int> AddRegistrationAsync(EventRegistration registration);
        Task<bool> IsUserRegisteredForEventAsync(int userId, int eventId);
    }


}
