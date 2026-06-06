using System;
using System.Threading.Tasks;
using event_ticket.Models.DTOs.Events;
using event_ticket.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace event_ticket.Controllers.Events
{
    [ApiController]
    [Route("api/coupons")]
    [Authorize]
    public class CouponController : ControllerBase
    {
        private readonly ICouponRepository _couponRepository;

        public CouponController(ICouponRepository couponRepository)
        {
            _couponRepository = couponRepository;
        }

        [HttpPost("validate")]
        public async Task<IActionResult> ValidateCoupon([FromBody] CouponValidationRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var coupon = await _couponRepository.GetByCodeAsync(request.Code.Trim().ToUpper());
            if (coupon == null)
            {
                return Ok(new CouponValidationResponse
                {
                    IsValid = false,
                    Message = "Mã giảm giá không tồn tại.",
                    DiscountAmount = 0
                });
            }

            if (!coupon.IsActive || coupon.StartDate > DateTime.Now || coupon.EndDate < DateTime.Now)
            {
                return Ok(new CouponValidationResponse
                {
                    IsValid = false,
                    Message = "Mã giảm giá đã hết hạn hoặc chưa được kích hoạt.",
                    DiscountAmount = 0
                });
            }

            if (coupon.UsageLimit.HasValue && coupon.UsageCount >= coupon.UsageLimit)
            {
                return Ok(new CouponValidationResponse
                {
                    IsValid = false,
                    Message = "Mã giảm giá đã hết số lượt sử dụng.",
                    DiscountAmount = 0
                });
            }

            if (request.OrderAmount < coupon.MinOrderAmount)
            {
                return Ok(new CouponValidationResponse
                {
                    IsValid = false,
                    Message = $"Mã giảm giá này chỉ áp dụng cho đơn hàng từ {coupon.MinOrderAmount:N0} đ trở lên.",
                    DiscountAmount = 0
                });
            }

            decimal discountAmount = 0;
            if (coupon.DiscountType.Equals("Percentage", StringComparison.OrdinalIgnoreCase))
            {
                discountAmount = request.OrderAmount * (coupon.Value / 100);
                if (coupon.MaxDiscountAmount.HasValue && discountAmount > coupon.MaxDiscountAmount.Value)
                {
                    discountAmount = coupon.MaxDiscountAmount.Value;
                }
            }
            else // Fixed
            {
                discountAmount = coupon.Value;
            }

            if (discountAmount > request.OrderAmount)
            {
                discountAmount = request.OrderAmount;
            }

            return Ok(new CouponValidationResponse
            {
                IsValid = true,
                Message = "Áp dụng mã giảm giá thành công!",
                DiscountAmount = discountAmount,
                CouponId = coupon.Id
            });
        }

        [HttpGet]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> GetAllCoupons()
        {
            try
            {
                var coupons = await _couponRepository.GetAllAsync();
                return Ok(coupons);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Lỗi khi lấy danh sách mã giảm giá: " + ex.Message });
            }
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> GetCouponById(int id)
        {
            try
            {
                var coupon = await _couponRepository.GetByIdAsync(id);
                if (coupon == null)
                {
                    return NotFound(new { Message = "Mã giảm giá không tồn tại." });
                }
                return Ok(coupon);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Lỗi khi lấy chi tiết mã giảm giá: " + ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> CreateCoupon([FromBody] event_ticket.Models.Entities.Coupon coupon)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var existing = await _couponRepository.GetByCodeAsync(coupon.Code.Trim().ToUpper());
                if (existing != null)
                {
                    return Conflict(new { Message = "Mã giảm giá này đã tồn tại." });
                }

                coupon.Code = coupon.Code.Trim().ToUpper();
                coupon.CreatedAt = DateTime.Now;
                if (coupon.StartDate.Kind == DateTimeKind.Unspecified) coupon.StartDate = DateTime.SpecifyKind(coupon.StartDate, DateTimeKind.Local);
                if (coupon.EndDate.Kind == DateTimeKind.Unspecified) coupon.EndDate = DateTime.SpecifyKind(coupon.EndDate, DateTimeKind.Local);

                var newId = await _couponRepository.CreateAsync(coupon);
                coupon.Id = newId;
                return CreatedAtAction(nameof(GetCouponById), new { id = newId }, coupon);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Lỗi khi tạo mã giảm giá: " + ex.Message });
            }
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> UpdateCoupon(int id, [FromBody] event_ticket.Models.Entities.Coupon coupon)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var existing = await _couponRepository.GetByIdAsync(id);
                if (existing == null)
                {
                    return NotFound(new { Message = "Mã giảm giá không tồn tại." });
                }

                if (!existing.Code.Equals(coupon.Code.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    var duplicate = await _couponRepository.GetByCodeAsync(coupon.Code.Trim().ToUpper());
                    if (duplicate != null)
                    {
                        return Conflict(new { Message = "Mã giảm giá này đã tồn tại." });
                    }
                }

                coupon.Id = id;
                coupon.Code = coupon.Code.Trim().ToUpper();
                if (coupon.StartDate.Kind == DateTimeKind.Unspecified) coupon.StartDate = DateTime.SpecifyKind(coupon.StartDate, DateTimeKind.Utc);
                if (coupon.EndDate.Kind == DateTimeKind.Unspecified) coupon.EndDate = DateTime.SpecifyKind(coupon.EndDate, DateTimeKind.Utc);
                coupon.CreatedAt = existing.CreatedAt;

                var success = await _couponRepository.UpdateAsync(coupon);
                if (success)
                {
                    return Ok(coupon);
                }
                return BadRequest(new { Message = "Không thể cập nhật mã giảm giá." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Lỗi khi cập nhật mã giảm giá: " + ex.Message });
            }
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> DeleteCoupon(int id)
        {
            try
            {
                var existing = await _couponRepository.GetByIdAsync(id);
                if (existing == null)
                {
                    return NotFound(new { Message = "Mã giảm giá không tồn tại." });
                }

                var success = await _couponRepository.DeleteAsync(id);
                if (success)
                {
                    return Ok(new { Message = "Đã xóa mã giảm giá thành công." });
                }
                return BadRequest(new { Message = "Không thể xóa mã giảm giá." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Lỗi khi xóa mã giảm giá: " + ex.Message });
            }
        }
    }
}
