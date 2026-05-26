using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs.Registrations
{
    public class EventRegistrationRequest
    {
        [Required(ErrorMessage = "ID sự kiện là bắt buộc.")]
        public int EventId { get; set; }
    }
}
