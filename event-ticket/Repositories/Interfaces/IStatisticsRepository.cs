using System.Threading.Tasks;
using event_ticket.Models.DTOs.Statistics;

namespace event_ticket.Repositories.Interfaces
{
    public interface IStatisticsRepository
    {
        Task<OverallRevenueDto> GetOverallRevenueAsync();
        Task<RevenueStatisticsDto?> GetEventRevenueAsync(int eventId);
        Task<RevenueChartDto> GetRevenueChartDataAsync();
    }
}
