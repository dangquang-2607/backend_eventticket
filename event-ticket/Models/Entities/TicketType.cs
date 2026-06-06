using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace event_ticket.Models.Entities
{
    public class TicketType
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên loại vé là bắt buộc.")]
        [StringLength(100, ErrorMessage = "Tên loại vé không được vượt quá 100 ký tự.")]
        public string Name { get; set; } = default!;

        [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Giá vé là bắt buộc.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Số lượng vé là bắt buộc.")]
        public int Quantity { get; set; }

        [Required(ErrorMessage = "Số lượng vé đã bán là bắt buộc.")]
        public int QuantitySold { get; set; } = 0;

        [Required(ErrorMessage = "Sự kiện là bắt buộc.")]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        [Required(ErrorMessage = "Ngày bắt đầu bán là bắt buộc.")]
        public DateTime StartSaleDate { get; set; }

        [Required(ErrorMessage = "Ngày kết thúc bán là bắt buộc.")]
        public DateTime EndSaleDate { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
