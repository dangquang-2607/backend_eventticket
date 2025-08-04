using event_management.Models.DTOs;
using event_ticket.Repositories;
using event_ticket.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace event_ticket.Controllers
{
    [ApiController]
    [Route("api/profile")]
    [Authorize]
    public class ProfileController : ControllerBase
    {
        private readonly IUserRepository _userRepository;

        public ProfileController(IUserRepository userRepository)
        {
            _userRepository = userRepository;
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
    }
}
