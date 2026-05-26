namespace event_ticket.Models.DTOs.Statistics
{
    public class OverallRevenueDto
    {
        public decimal TotalRevenue { get; set; }
        public int TotalTicketsSold { get; set; }
        public int TotalEvents { get; set; }
        public List<RevenueStatisticsDto> EventRevenues { get; set; } = new List<RevenueStatisticsDto>();
    }
}
