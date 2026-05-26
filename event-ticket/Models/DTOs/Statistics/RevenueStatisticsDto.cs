namespace event_ticket.Models.DTOs.Statistics
{
    public class RevenueStatisticsDto
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; } = default!;
        public decimal TotalRevenue { get; set; }
        public int TotalTicketsSold { get; set; }
    }
}
