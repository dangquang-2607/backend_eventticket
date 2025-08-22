using System.ComponentModel.DataAnnotations;

namespace event_management.Models.DTOs
{
    public class AddEventMemberDto
    {
        [Required]
        public int UserId { get; set; }
    }
}
