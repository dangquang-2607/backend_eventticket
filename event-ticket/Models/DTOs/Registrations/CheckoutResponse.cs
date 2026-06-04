using System;

namespace event_ticket.Models.DTOs.Registrations
{
    public class CheckoutResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = default!;
        public int? RegistrationId { get; set; }
        public int? InvoiceId { get; set; }
        public string? InvoiceCode { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public string PaymentStatus { get; set; } = "Pending";
        public string PaymentMethod { get; set; } = "VietQR";
    }
}
