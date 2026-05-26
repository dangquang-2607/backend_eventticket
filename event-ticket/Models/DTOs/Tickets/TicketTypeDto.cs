namespace event_ticket.Models.DTOs.Tickets
{
    public class TicketTypeDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public int QuantitySold { get; set; }
        public int AvailableQuantity => Quantity - QuantitySold;
        public int EventId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
