using event_ticket.Models.DTOs.Registrations;
using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;
using event_ticket.Services.Interfaces;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;

namespace event_ticket.Services.Implementations
{
    public class RegistrationService : IRegistrationService
    {
        private readonly IEventRepository _eventRepository;
        private readonly IRegistrationRepository _registrationRepository;
        private readonly IUserRepository _userRepository;
        private readonly IEmailService _emailService;
        private readonly ITicketTypeRepository _ticketTypeRepository;
        private readonly ICouponRepository _couponRepository;

        public RegistrationService(IEventRepository eventRepository,
                                   IRegistrationRepository registrationRepository,
                                   IUserRepository userRepository,
                                   IEmailService emailService,
                                   ITicketTypeRepository ticketTypeRepository,
                                   ICouponRepository couponRepository)
        {
            _eventRepository = eventRepository;
            _registrationRepository = registrationRepository;
            _userRepository = userRepository;
            _emailService = emailService;
            _ticketTypeRepository = ticketTypeRepository;
            _couponRepository = couponRepository;
        }

        public async Task<(bool Success, string Message, int? RegistrationId)> RegisterUserForEventAsync(int userId, string userEmail, int eventId)
        {
            var eventDetails = await _eventRepository.GetByIdAsync(eventId);
            if (eventDetails is null)
            {
                return (false, "Sự kiện không tồn tại.", null);
            }

            if (await _registrationRepository.IsUserRegisteredForEventAsync(userId, eventId))
            {
                return (false, "Bạn đã đăng ký sự kiện này rồi.", null);
            }

            var newRegistration = new EventRegistration
            {
                EventId = eventId,
                UserId = userId,
                RegistrationDate = DateTime.UtcNow
            };

            int registrationId = await _registrationRepository.AddRegistrationAsync(newRegistration);
            if (registrationId <= 0)
            {
                return (false, "Không thể hoàn tất đăng ký sự kiện. Vui lòng thử lại.", null);
            }

            var userAccount = await _userRepository.GetUserByIdAsync(userId);
            string attendeeName = userAccount?.UserName ?? "Người tham dự không xác định";

            var qrCodeContent = new QrCodeContentDto
            {
                EventName = eventDetails.Title,
                AttendeeName = attendeeName,
                AttendeeEmail = userEmail
            };

            bool emailSent = await _emailService.SendEventRegistrationEmailAsync(userEmail, eventDetails, qrCodeContent);

            if (emailSent)
            {
                return (true, "Đăng ký sự kiện thành công và email xác nhận đã được gửi.", registrationId);
            }
            else
            {
                return (true, "Đăng ký sự kiện thành công, nhưng không thể gửi email xác nhận. Vui lòng kiểm tra lại địa chỉ email hoặc liên hệ hỗ trợ.", registrationId);
            }
        }
        public async Task<bool> CancelRegistrationAsync(int registrationId, int userId)
        {
            var registration = await _registrationRepository.GetRegistrationByIdAsync(registrationId);
            if (registration is null)
            {
                return false;
            }

            if (registration.UserId != userId)
            {
                return false;
            }

            return await _registrationRepository.DeleteRegistrationAsync(registrationId);
        }

        public async Task<CheckoutResponse> CheckoutAsync(int userId, string userEmail, CheckoutRequest request)
        {
            // 1. Tính tổng tiền gốc từ cơ sở dữ liệu
            decimal subtotal = 0;
            foreach (var sel in request.Tickets)
            {
                var tt = await _ticketTypeRepository.GetTicketTypeByIdAsync(sel.TicketTypeId);
                if (tt == null || tt.EventId != request.EventId)
                {
                    return new CheckoutResponse { Success = false, Message = $"Loại vé ID {sel.TicketTypeId} không tồn tại hoặc không thuộc sự kiện này." };
                }
                subtotal += tt.Price * sel.Quantity;
            }

            // 2. Áp dụng mã giảm giá nếu có
            int? couponId = null;
            decimal discountAmount = 0;
            if (!string.IsNullOrWhiteSpace(request.CouponCode))
            {
                var coupon = await _couponRepository.GetByCodeAsync(request.CouponCode.Trim().ToUpper());
                if (coupon == null || !coupon.IsActive || coupon.StartDate > DateTime.Now || coupon.EndDate < DateTime.Now)
                {
                    return new CheckoutResponse { Success = false, Message = "Mã giảm giá không tồn tại hoặc đã hết hạn." };
                }

                if (coupon.UsageLimit.HasValue && coupon.UsageCount >= coupon.UsageLimit)
                {
                    return new CheckoutResponse { Success = false, Message = "Mã giảm giá đã đạt giới hạn lượt sử dụng." };
                }

                if (subtotal < coupon.MinOrderAmount)
                {
                    return new CheckoutResponse { Success = false, Message = $"Mã giảm giá này chỉ áp dụng cho đơn hàng tối thiểu {coupon.MinOrderAmount:N0} đ." };
                }

                if (coupon.DiscountType.Equals("Percentage", StringComparison.OrdinalIgnoreCase))
                {
                    discountAmount = subtotal * (coupon.Value / 100);
                    if (coupon.MaxDiscountAmount.HasValue && discountAmount > coupon.MaxDiscountAmount.Value)
                    {
                        discountAmount = coupon.MaxDiscountAmount.Value;
                    }
                }
                else // Fixed
                {
                    discountAmount = coupon.Value;
                }

                if (discountAmount > subtotal)
                {
                    discountAmount = subtotal;
                }

                couponId = coupon.Id;
            }

            decimal finalAmount = subtotal - discountAmount;

            // 3. Thực hiện checkout qua repository
            var (success, message, regId, invoiceId, invoiceCode) = await _registrationRepository.ProcessCheckoutAsync(
                userId,
                request,
                couponId,
                subtotal,
                discountAmount,
                finalAmount
            );

            if (success)
            {
                // Tăng lượt sử dụng của Coupon
                if (couponId.HasValue)
                {
                    await _couponRepository.IncrementUsageCountAsync(couponId.Value);
                }

                // Nếu là miễn phí (giá bằng 0), tự động gửi email QR Code ngay lập tức
                if (finalAmount == 0)
                {
                    var eventDetails = await _eventRepository.GetByIdAsync(request.EventId);
                    var userAccount = await _userRepository.GetUserByIdAsync(userId);
                    string attendeeName = userAccount?.UserName ?? "Người tham dự";

                    var qrCodeContent = new QrCodeContentDto
                    {
                        EventName = eventDetails?.Title ?? "Sự kiện",
                        AttendeeName = attendeeName,
                        AttendeeEmail = userEmail
                    };

                    if (eventDetails != null)
                    {
                        await _emailService.SendEventRegistrationEmailAsync(userEmail, eventDetails, qrCodeContent);
                    }
                }
            }

            return new CheckoutResponse
            {
                Success = success,
                Message = message,
                RegistrationId = regId,
                InvoiceId = invoiceId,
                InvoiceCode = invoiceCode,
                TotalAmount = subtotal,
                DiscountAmount = discountAmount,
                FinalAmount = finalAmount,
                PaymentStatus = finalAmount > 0 ? "Pending" : "Success",
                PaymentMethod = finalAmount > 0 ? "VietQR" : "Miễn phí"
            };
        }

        public async Task<string?> GetInvoiceStatusAsync(int invoiceId)
        {
            return await _registrationRepository.GetInvoiceStatusAsync(invoiceId);
        }

        public async Task<bool> IsUserRegisteredForEventAsync(int userId, int eventId)
        {
            return await _registrationRepository.IsUserRegisteredForEventAsync(userId, eventId);
        }

        public async Task<int?> GetRegistrationIdAsync(int userId, int eventId)
        {
            return await _registrationRepository.GetRegistrationIdAsync(userId, eventId);
        }

        public async Task<bool> UpdateRegistrationInfoAsync(int registrationId, int userId, UpdateRegistrationInfoDto dto)
        {
            return await _registrationRepository.UpdateRegistrationInfoAsync(registrationId, userId, dto);
        }
    }
}
