using System;
using System.Collections.Generic;

namespace event_ticket.Models.DTOs.Statistics
{
    public class RevenueChartDto
    {
        public decimal TotalRevenue { get; set; }
        public int TotalTicketsSold { get; set; }
        public int TotalEvents { get; set; }
        public List<DailyRevenueDto> DailyRevenue { get; set; } = new();
        public List<TicketTypeRevenueDto> RevenueByTicketType { get; set; } = new();
        public List<EventRevenueDto> RevenueByEvent { get; set; } = new();
    }

    public class DailyRevenueDto
    {
        public string Date { get; set; } = default!; // "yyyy-MM-dd"
        public decimal Revenue { get; set; }
        public int TicketsSold { get; set; }
    }

    public class TicketTypeRevenueDto
    {
        public string TicketTypeName { get; set; } = default!;
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class EventRevenueDto
    {
        public string EventTitle { get; set; } = default!;
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
    }
}
