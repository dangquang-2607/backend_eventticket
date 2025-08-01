using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.Entities
{
    public class EventRegistration
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EventId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public string AttendeeEmail { get; set; } = default!;

        [Required]
        public DateTime RegistrationDate { get; set; } = DateTime.UtcNow;

        [ForeignKey("EventId")]
        public Event Event { get; set; } = default!;

        [ForeignKey("UserId")]
        public UserAccount UserAccount { get; set; } = default!;
    }
}
