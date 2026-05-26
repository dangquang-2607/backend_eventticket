using event_ticket.Models.Entities;

namespace event_ticket.Repositories.Interfaces
{
    public interface IEventRepository
    {
        Task<Event?> GetByIdAsync(int id);
        Task<IEnumerable<Event>> GetAllAsync();
        Task<IEnumerable<Event>> GetByUserAsync(int userId);
        Task<int> CreateAsync(Event @event);
        Task<bool> UpdateAsync(Event @event);
        Task<bool> DeleteAsync(int id);
    }
}
