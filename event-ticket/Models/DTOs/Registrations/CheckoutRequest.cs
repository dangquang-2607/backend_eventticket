using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs.Registrations
{
    public class CheckoutRequest
    {
        [Required(ErrorMessage = "ID sự kiện là bắt buộc.")]
        public int EventId { get; set; }

        public string? CouponCode { get; set; }

        [Required(ErrorMessage = "Danh sách vé không được để trống.")]
        [MinLength(1, ErrorMessage = "Phải chọn ít nhất một vé.")]
        public List<TicketSelectionDto> Tickets { get; set; } = new();
    }

    public class TicketSelectionDto
    {
        [Required]
        public int TicketTypeId { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng vé phải lớn hơn 0.")]
        public int Quantity { get; set; }
    }
}
