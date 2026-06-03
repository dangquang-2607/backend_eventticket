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
        [HttpGet("email/confirm-change")]
        public async Task<IActionResult> ConfirmEmailChange([FromQuery] string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return BadRequest("Token không được để trống.");
            }

            var tokenData = _tokenService.ValidateEmailChangeToken(token);

            if (tokenData.userId == null || string.IsNullOrEmpty(tokenData.newEmail))
            {
                return BadRequest("Token không hợp lệ hoặc đã hết hạn.");
            }

            var user = await _userRepository.GetUserByIdAsync(tokenData.userId.Value);
            if (user == null)
            {
                return NotFound("Người dùng không tồn tại.");
            }

            if (user.EmailChangeToken != token || user.PendingEmail != tokenData.newEmail)
            {
                return BadRequest("Yêu cầu xác nhận không hợp lệ hoặc đã bị thay đổi.");
            }

            var isUpdated = await _userRepository.ConfirmEmailChangeAsync(user.Id, token);

            if (!isUpdated)
            {
                return StatusCode(500, "Không thể xác nhận thay đổi email. Vui lòng thử lại.");
            }

            return Ok(new { message = "Địa chỉ email đã được cập nhật thành công." });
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
