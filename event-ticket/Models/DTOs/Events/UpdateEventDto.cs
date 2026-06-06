using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs.Events
{
    public class UpdateEventDto
    {
        public string? Title { get; set; }

        public string? Description { get; set; }

        public string? Location { get; set; }

        public DateTime? StartTime { get; set; }

        public DateTime? EndTime { get; set; }

        public string? Status { get; set; }

        public int? MaxAttendees { get; set; }

        public decimal? TicketPrice { get; set; }

        public bool? IsRegistrationOpen { get; set; }

        public string? ImageUrl { get; set; }
    }
}
