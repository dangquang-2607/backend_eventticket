using event_ticket.Models.DTOs.Registrations;
using event_ticket.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace event_ticket.Controllers.Registrations
{
    [ApiController]
    [Route("api/registrations")]
    [Authorize]
    public class RegistrationController : ControllerBase
    {
        private readonly IRegistrationService _registrationService;
        private readonly ITokenService _tokenService;

        public RegistrationController(IRegistrationService registrationService, ITokenService tokenService)
        {
            _registrationService = registrationService;
            _tokenService = tokenService;
        }

        [HttpPost("register-event")]
        public async Task<IActionResult> RegisterForEvent([FromBody] EventRegistrationRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            var userEmailClaim = User.FindFirst(ClaimTypes.Email);

            if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            if (userEmailClaim is null || string.IsNullOrWhiteSpace(userEmailClaim.Value))
            {
                return Unauthorized("Không tìm thấy địa chỉ email của người dùng. Vui lòng đảm bảo hồ sơ của bạn có email.");
            }

            string recipientEmail = userEmailClaim.Value;

            var (success, message, registrationId) = await _registrationService.RegisterUserForEventAsync(
                userId,
                recipientEmail,
                request.EventId
            );

            if (success)
            {
                return Ok(new { Message = message, RegistrationId = registrationId });
            }
            else
            {
                return BadRequest(new { Message = message });
            }
        }
        [HttpPost("cancel-registration/{eventId}")]
        [Authorize]
        public async Task<IActionResult> CancelRegistration(int eventId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            var registrationId = await _registrationService.GetRegistrationIdAsync(userId, eventId);
            if (registrationId == null)
            {
                return NotFound("Không tìm thấy đăng ký hoặc bạn không có quyền hủy.");
            }

            var success = await _registrationService.CancelRegistrationAsync(registrationId.Value, userId);
            if (success)
            {
                return Ok(new { Message = "Hủy đăng ký thành công" });
            }
            else
            {
                return BadRequest("Không thể hủy đăng ký.");
            }
        }
        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            var userEmailClaim = User.FindFirst(ClaimTypes.Email);

            if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            if (userEmailClaim is null || string.IsNullOrWhiteSpace(userEmailClaim.Value))
            {
                return Unauthorized("Không tìm thấy địa chỉ email của người dùng. Vui lòng đảm bảo hồ sơ của bạn có email.");
            }

            string recipientEmail = userEmailClaim.Value;
            var response = await _registrationService.CheckoutAsync(userId, recipientEmail, request);

            if (response.Success)
            {
                return Ok(response);
            }
            else
            {
                return BadRequest(new { Message = response.Message });
            }
        }

        [HttpGet("invoices/status/{invoiceId:int}")]
        public async Task<IActionResult> GetInvoiceStatus(int invoiceId)
        {
            var status = await _registrationService.GetInvoiceStatusAsync(invoiceId);
            if (status == null)
            {
                return NotFound("Không tìm thấy hóa đơn này.");
            }
            return Ok(new { InvoiceId = invoiceId, PaymentStatus = status });
        }

        [HttpPost("validate-qr")]
        [AllowAnonymous]
        public IActionResult ValidateEventQr([FromBody] ValidateQrRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.QrToken))
            {
                return BadRequest(new { Message = "QR token không hợp lệ." });
            }

            var qrContent = _tokenService.ValidateEventQrToken(request.QrToken);
            if (qrContent == null)
            {
                return BadRequest(new { Message = "QR token không hợp lệ hoặc đã hết hạn." });
            }

            return Ok(new
            {
                Message = "QR token hợp lệ.",
                EventName = qrContent.EventName,
                AttendeeName = qrContent.AttendeeName,
                AttendeeEmail = qrContent.AttendeeEmail
            });
        }

        [HttpGet("check/{eventId:int}")]
        public async Task<IActionResult> CheckRegistration(int eventId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            var isRegistered = await _registrationService.IsUserRegisteredForEventAsync(userId, eventId);
            int? registrationId = isRegistered
                ? await _registrationService.GetRegistrationIdAsync(userId, eventId)
                : null;

            return Ok(new { IsRegistered = isRegistered, RegistrationId = registrationId });
        }

        [HttpPut("update-info/{registrationId:int}")]
        [Authorize]
        public async Task<IActionResult> UpdateRegistrationInfo(int registrationId, [FromBody] UpdateRegistrationInfoDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            var success = await _registrationService.UpdateRegistrationInfoAsync(registrationId, userId, request);
            
            if (success)
            {
                return Ok(new { Message = "Cập nhật thông tin đăng ký thành công" });
            }
            
            return BadRequest(new { Message = "Không thể cập nhật thông tin đăng ký hoặc bạn không có quyền." });
        }
    }
}
