namespace event_ticket.Models.DTOs
{
    public class QrCodeContentDto
    {
        public string EventName { get; set; } = default!;
        public string AttendeeName { get; set; } = default!;
        public string AttendeeEmail { get; set; } = default!;
    }
}
