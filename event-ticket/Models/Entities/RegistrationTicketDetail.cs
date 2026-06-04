using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace event_ticket.Models.Entities
{
    public class RegistrationTicketDetail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int RegistrationId { get; set; }

        [Required]
        public int TicketTypeId { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [ForeignKey("RegistrationId")]
        public EventRegistration? Registration { get; set; }

        [ForeignKey("TicketTypeId")]
        public TicketType? TicketType { get; set; }
    }
}
