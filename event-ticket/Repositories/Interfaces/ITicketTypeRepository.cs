using event_ticket.Models.Entities;

namespace event_ticket.Repositories.Interfaces
{
    public interface ITicketTypeRepository
    {
        Task<List<TicketType>> GetTicketTypesByEventIdAsync(int eventId);
        Task<TicketType?> GetTicketTypeByIdAsync(int id);
        Task<int> CreateTicketTypeAsync(TicketType ticketType);
        Task<bool> UpdateTicketTypeAsync(TicketType ticketType);
        Task<bool> DeleteTicketTypeAsync(int id);
        Task<List<TicketType>> GetAllTicketTypesAsync();
    }
}
