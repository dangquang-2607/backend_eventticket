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

        // Thêm các trường thông tin cá nhân
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? ContactEmail { get; set; }
        public string? IdentityCard { get; set; }
        public string? Nationality { get; set; }
        public string? Country { get; set; }
        public string? City { get; set; }
        public string? Gender { get; set; }
        public DateTime? BirthDate { get; set; }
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
