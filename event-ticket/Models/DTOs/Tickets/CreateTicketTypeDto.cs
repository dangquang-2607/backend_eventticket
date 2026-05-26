namespace event_ticket.Models.DTOs.Tickets
{
    public class CreateTicketTypeDto
    {
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
    }
}
