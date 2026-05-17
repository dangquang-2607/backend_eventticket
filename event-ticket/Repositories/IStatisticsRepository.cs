using event_ticket.Models.DTOs;

namespace event_ticket.Repositories
{
    public interface IStatisticsRepository
    {
        Task<OverallRevenueDto> GetOverallRevenueAsync();
        Task<RevenueStatisticsDto?> GetEventRevenueAsync(int eventId);
    }
}
