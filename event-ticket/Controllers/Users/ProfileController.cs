using BCrypt.Net;
using event_ticket.Models.DTOs.Users;
using event_ticket.Repositories.Interfaces;
using event_ticket.Services.Interfaces;
using event_ticket.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace event_ticket.Controllers.Users
{
    [ApiController]
    [Route("api/profile")]
    [Authorize]
    public class ProfileController : ControllerBase
    {
        private readonly IUserRepository _userRepository;
        private readonly IEmailService _emailService;
        private readonly ITokenService _tokenService;
        public ProfileController(IUserRepository userRepository, IEmailService emailService, ITokenService tokenService)
        {
            _userRepository = userRepository;
            _emailService = emailService;
            _tokenService = tokenService;
        }
        [HttpGet]
        public async Task<IActionResult> GetUserProfile()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            var userProfile = await _userRepository.GetUserByIdAsync(userId);
            if (userProfile is null)
            {
                return NotFound("Thông tin profile người dùng không được tìm thấy.");
            }

            var profileResponseDto = new ProfileResponseDto
            {
                Id = userProfile.Id,
                Username = userProfile.UserName,
                Role = userProfile.Role,
                Email = userProfile.Email
            };

            return Ok(profileResponseDto);
        }
        [HttpPost("email/request-change")]
        public async Task<IActionResult> RequestEmailChange([FromBody] EmailChangeRequestDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            var user = await _userRepository.GetUserByIdAsync(userId);
            if (user == null)
            {
                return NotFound("Người dùng không được tìm thấy.");
            }

            if (user.IsProtected)
            {
                return BadRequest("Không thể thay đổi email của tài khoản được bảo vệ.");
            }

/*            var existingUserWithNewEmail = await _userRepository.GetUserByPendingEmailAsync(dto.NewEmail);
            if (existingUserWithNewEmail != null)
            {
                return BadRequest("Địa chỉ email này đã được sử dụng. Vui lòng sử dụng địa chỉ email khác.");
            }*/

            var token = _tokenService.GenerateEmailChangeToken(userId, dto.NewEmail);

            var updated = await _userRepository.UpdatePendingEmailAsync(userId, dto.NewEmail, token);
            if (!updated)
            {
                return StatusCode(500, "Không thể cập nhật yêu cầu thay đổi email.");
            }

            var emailSent = await _emailService.SendEmailChangeConfirmation(user.Email, dto.NewEmail, token);

            if (emailSent)
            {
                return Ok(new { message = "Email xác nhận đã được gửi đến địa chỉ mới. Vui lòng kiểm tra hộp thư của bạn." });
            }

            return StatusCode(500, "Không thể gửi email xác nhận. Vui lòng thử lại.");
        }
        [AllowAnonymous]
        [HttpGet("email/confirm-change")]
        public async Task<IActionResult> ConfirmEmailChange([FromQuery] string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return Content(BuildResultHtml(false, "Token không được để trống."), "text/html");
            }

            var tokenData = _tokenService.ValidateEmailChangeToken(token);

            if (tokenData.userId == null || string.IsNullOrEmpty(tokenData.newEmail))
            {
                return Content(BuildResultHtml(false, "Token không hợp lệ hoặc đã hết hạn. Vui lòng yêu cầu thay đổi email lại."), "text/html");
            }

            var user = await _userRepository.GetUserByIdAsync(tokenData.userId.Value);
            if (user == null)
            {
                return Content(BuildResultHtml(false, "Người dùng không tồn tại."), "text/html");
            }

            if (user.EmailChangeToken != token || user.PendingEmail != tokenData.newEmail)
            {
                return Content(BuildResultHtml(false, "Yêu cầu xác nhận không hợp lệ hoặc đã bị thay đổi."), "text/html");
            }

            var isUpdated = await _userRepository.ConfirmEmailChangeAsync(user.Id, token);

            if (!isUpdated)
            {
                return Content(BuildResultHtml(false, "Không thể xác nhận thay đổi email. Vui lòng thử lại."), "text/html");
            }

            return Content(BuildResultHtml(true, $"Địa chỉ email của bạn đã được cập nhật thành <strong>{tokenData.newEmail}</strong>. Bạn có thể quay lại ứng dụng."), "text/html");
        }

        private static string BuildResultHtml(bool success, string message)
        {
            var icon = success ? "✅" : "❌";
            var title = success ? "Xác nhận thành công" : "Xác nhận thất bại";
            var color = success ? "#10b981" : "#ef4444";
            var bgColor = success ? "#d1fae5" : "#fee2e2";

            return
                "<!DOCTYPE html>" +
                "<html lang=\"vi\">" +
                "<head>" +
                "<meta charset=\"UTF-8\">" +
                "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">" +
                $"<title>{title}</title>" +
                "<style>" +
                "* { margin: 0; padding: 0; box-sizing: border-box; }" +
                "body {" +
                "  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;" +
                "  background: linear-gradient(135deg, #1e1e2e 0%, #2d2d44 100%);" +
                "  min-height: 100vh;" +
                "  display: flex;" +
                "  align-items: center;" +
                "  justify-content: center;" +
                "  padding: 20px;" +
                "}" +
                ".card {" +
                "  background: #ffffff;" +
                "  border-radius: 20px;" +
                "  padding: 48px 40px;" +
                "  max-width: 480px;" +
                "  width: 100%;" +
                "  text-align: center;" +
                "  box-shadow: 0 25px 60px rgba(0,0,0,0.3);" +
                "}" +
                ".icon-wrap {" +
                "  width: 80px;" +
                "  height: 80px;" +
                "  border-radius: 50%;" +
                $"  background: {bgColor};" +
                "  display: flex;" +
                "  align-items: center;" +
                "  justify-content: center;" +
                "  margin: 0 auto 24px;" +
                "  font-size: 36px;" +
                "}" +
                "h1 {" +
                "  font-size: 24px;" +
                "  font-weight: 700;" +
                $"  color: {color};" +
                "  margin-bottom: 16px;" +
                "}" +
                "p {" +
                "  font-size: 15px;" +
                "  color: #6b7280;" +
                "  line-height: 1.6;" +
                "}" +
                "p strong {" +
                "  color: #111827;" +
                "  font-weight: 600;" +
                "}" +
                ".footer {" +
                "  margin-top: 32px;" +
                "  font-size: 13px;" +
                "  color: #9ca3af;" +
                "}" +
                "</style>" +
                "</head>" +
                "<body>" +
                "<div class=\"card\">" +
                $"<div class=\"icon-wrap\">{icon}</div>" +
                $"<h1>{title}</h1>" +
                $"<p>{message}</p>" +
                "<div class=\"footer\">Event Ticket &mdash; Ứng dụng đặt vé sự kiện</div>" +
                "</div>" +
                "</body>" +
                "</html>";
        }
        [HttpPut("password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            var userToUpdate = await _userRepository.GetUserByIdAsync(userId);
            if (userToUpdate == null)
            {
                return NotFound("Người dùng không được tìm thấy.");
            }

            if (userToUpdate.IsProtected)
            {
                return BadRequest("Không thể thay đổi mật khẩu của tài khoản được bảo vệ.");
            }

            // Hỗ trợ cả BCrypt (tài khoản mới) và SHA256 (tài khoản cũ)
            bool isCurrentPasswordValid;
            if (userToUpdate.PasswordHash.StartsWith("$2a$") ||
                userToUpdate.PasswordHash.StartsWith("$2b$") ||
                userToUpdate.PasswordHash.StartsWith("$2y$") ||
                userToUpdate.PasswordHash.StartsWith("$2x$"))
            {
                isCurrentPasswordValid = BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, userToUpdate.PasswordHash);
            }
            else
            {
                isCurrentPasswordValid = ShaPasswordHasher.VerifyPassword(dto.CurrentPassword, userToUpdate.Salt, userToUpdate.PasswordHash);
            }

            if (!isCurrentPasswordValid)
            {
                return BadRequest("Mật khẩu hiện tại không chính xác.");
            }

            // Lưu mật khẩu mới bằng BCrypt (đồng nhất với phương thức đăng ký)
            var newPasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            userToUpdate.PasswordHash = newPasswordHash;
            userToUpdate.Salt = "";

            var isUpdated = await _userRepository.UpdateUserAsync(userToUpdate);
            if (!isUpdated)
            {
                return StatusCode(500, "Không thể cập nhật mật khẩu. Vui lòng thử lại.");
            }

            return Ok(new { message = "Cập nhật mật khẩu thành công." });
        }

        [HttpGet("attended-events")]
        public async Task<IActionResult> GetAttendedEvents()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            var attendedEvents = await _userRepository.GetUserRegistrationHistoryAsync(userId);
            return Ok(attendedEvents);
        }
    }
}
