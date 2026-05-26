using event_ticket.Models.DTOs;
using event_ticket.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace event_ticket.Controllers
{
    [ApiController]
    [Route("api/admin")]
    [Authorize]
    public class AdminController : ControllerBase
    {
        private readonly IUserRepository _userRepository;
        private readonly IStatisticsRepository _statisticsRepository;

        public AdminController(IUserRepository userRepository, IStatisticsRepository statisticsRepository)
        {
            _userRepository = userRepository;
            _statisticsRepository = statisticsRepository;
        }

        // User Management APIs
        /// <summary>
        /// Lấy danh sách tất cả người dùng
        /// </summary>
        [HttpGet("users")]
        [Authorize(Roles = "Organizer")]
        public async Task<ActionResult<List<UserResponseDto>>> GetAllUsers()
        {
            var users = await _userRepository.GetAllUsersAsync();
            var userDtos = users.Select(u => new UserResponseDto
            {
                Id = u.Id,
                UserName = u.UserName,
                Email = u.Email,
                Role = u.Role,
                IsLocked = u.IsLocked,
                CreatedAt = u.CreatedAt,
                LockedAt = u.LockedAt,
                IsProtected = u.IsProtected
            }).ToList();

            return Ok(userDtos);
        }

        /// <summary>
        /// Lấy thông tin chi tiết người dùng
        /// </summary>
        [HttpGet("users/{id}")]
        [Authorize(Roles = "Organizer")]
        public async Task<ActionResult<UserResponseDto>> GetUserById(int id)
        {
            var user = await _userRepository.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound("Người dùng không tồn tại.");
            }

            var userDto = new UserResponseDto
            {
                Id = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                Role = user.Role,
                IsLocked = user.IsLocked,
                CreatedAt = user.CreatedAt,
                LockedAt = user.LockedAt,
                IsProtected = user.IsProtected
            };

            return Ok(userDto);
        }

        /// <summary>
        /// Khóa tài khoản người dùng
        /// </summary>
        [HttpPut("users/{id}/lock")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> LockUser(int id)
        {
            var user = await _userRepository.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound("Người dùng không tồn tại.");
            }

            if (user.IsProtected)
            {
                return BadRequest("Không thể khóa tài khoản được bảo vệ.");
            }

            if (user.IsLocked)
            {
                return BadRequest("Tài khoản này đã bị khóa.");
            }

            var result = await _userRepository.LockUserAsync(id);
            if (result)
            {
                return Ok(new { Message = "Tài khoản đã bị khóa thành công." });
            }

            return BadRequest("Không thể khóa tài khoản.");
        }

        /// <summary>
        /// Mở khóa tài khoản người dùng
        /// </summary>
        [HttpPut("users/{id}/unlock")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> UnlockUser(int id)
        {
            var user = await _userRepository.GetUserByIdAsync(id);
            if (user.IsProtected)
            {
                return BadRequest("Không thể mở khóa tài khoản được bảo vệ.");
            }

            if (user == null)
            {
                return NotFound("Người dùng không tồn tại.");
            }

            if (!user.IsLocked)
            {
                return BadRequest("Tài khoản này không bị khóa.");
            }

            var result = await _userRepository.UnlockUserAsync(id);
            if (result)
            {
                return Ok(new { Message = "Tài khoản đã được mở khóa thành công." });
            }

            return BadRequest("Không thể mở khóa tài khoản.");
        }

        /// <summary>
        /// Xóa tài khoản người dùng
        /// </summary>
        [HttpDelete("users/{id}")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _userRepository.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound("Người dùng không tồn tại.");
            }

            if (user.IsProtected)
            {
                return BadRequest("Không thể xóa tài khoản được bảo vệ.");
            }

            var result = await _userRepository.DeleteUserAsync(id);
            if (result)
            {
                return Ok(new { Message = "Tài khoản đã được xóa thành công." });
            }

            return BadRequest("Không thể xóa tài khoản.");
        }

        // Revenue Statistics APIs
        /// <summary>
        /// Lấy thống kê doanh thu tổng quát
        /// </summary>
        [HttpGet("statistics/revenue")]
        [Authorize(Roles = "Organizer")]
        public async Task<ActionResult<OverallRevenueDto>> GetOverallRevenue()
        {
            var revenue = await _statisticsRepository.GetOverallRevenueAsync();
            return Ok(revenue);
        }

        /// <summary>
        /// Lấy thống kê doanh thu theo sự kiện
        /// </summary>
        [HttpGet("statistics/events/{id}/revenue")]
        [Authorize(Roles = "Organizer")]
        public async Task<ActionResult<RevenueStatisticsDto>> GetEventRevenue(int id)
        {
            var revenue = await _statisticsRepository.GetEventRevenueAsync(id);
            if (revenue == null)
            {
                return NotFound("Sự kiện không tồn tại.");
            }

            return Ok(revenue);
        }
    }
}
