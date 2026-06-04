using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs.Events
{
    public class CouponValidationRequest
    {
        [Required(ErrorMessage = "Mã giảm giá là bắt buộc.")]
        public string Code { get; set; } = default!;

        [Required(ErrorMessage = "Tổng tiền đơn hàng là bắt buộc.")]
        public decimal OrderAmount { get; set; }
    }

    public class CouponValidationResponse
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = default!;
        public decimal DiscountAmount { get; set; }
        public int? CouponId { get; set; }
    }
}
