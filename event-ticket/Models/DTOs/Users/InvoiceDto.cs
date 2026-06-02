using System;

namespace event_ticket.Models.DTOs.Users
{
    public class InvoiceDto
    {
        public int Id { get; set; }
        public string InvoiceCode { get; set; } = default!;
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = default!;
        public string PaymentStatus { get; set; } = default!;
        public DateTime IssuedDate { get; set; }
        public string EventTitle { get; set; } = default!;
        public string EventLocation { get; set; } = default!;
        public DateTime EventStartTime { get; set; }
    }
}
