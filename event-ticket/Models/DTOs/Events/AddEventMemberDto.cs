using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs.Events
{
    public class AddEventMemberDto
    {
        [Required]
        public int UserId { get; set; }
    }
}
