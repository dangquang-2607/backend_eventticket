using event_ticket.Models.DTOs;
using event_ticket.Models.DTOs.Users;
using event_ticket.Models.DTOs.Statistics;
using event_ticket.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using Swashbuckle.AspNetCore.Annotations;

namespace event_ticket.Controllers.Users
{
    /// <summary>
    /// Quản lý người dùng và thống kê (chỉ dành cho Organizer/Admin)
    /// </summary>
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "Organizer")]
    [Produces("application/json")]
    public class AdminController : ControllerBase
    {
        private readonly IUserRepository _userRepository;
        private readonly IStatisticsRepository _statisticsRepository;

        public AdminController(IUserRepository userRepository, IStatisticsRepository statisticsRepository)
        {
            _userRepository = userRepository;
            _statisticsRepository = statisticsRepository;
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out var id) ? id : 0;
        }

        // ─── User Management ───────────────────────────────────────────────

        /// <summary>
        /// Lấy danh sách người dùng (hỗ trợ tìm kiếm, lọc, phân trang)
        /// </summary>
        /// <param name="search">Tìm theo username hoặc email (LIKE)</param>
        /// <param name="role">Lọc theo role: user | Organizer</param>
        /// <param name="status">Lọc theo trạng thái: active | locked</param>
        /// <param name="page">Số trang (mặc định 1)</param>
        /// <param name="limit">Số bản ghi mỗi trang, tối đa 100 (mặc định 10)</param>
        /// <returns>Danh sách người dùng có phân trang</returns>
        [HttpGet("users")]
        [ProducesResponseType(typeof(PagedResult<UserResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedResult<UserResponseDto>>> GetAllUsers(
            [FromQuery] string? search,
            [FromQuery] string? role,
            [FromQuery] string? status,
            [FromQuery] int page = 1,
            [FromQuery] int limit = 10)
        {
            if (page < 1) page = 1;
            if (limit < 1) limit = 10;
            if (limit > 100) limit = 100;

            bool? isLocked = status?.ToLower() switch
            {
                "locked" => true,
                "active" => false,
                _ => null
            };

            var (users, total) = await _userRepository.GetUsersPagedAsync(search, role, isLocked, page, limit);

            var items = users.Select(u => new UserResponseDto
            {
                Id = u.Id,
                UserName = u.UserName,
                Email = u.Email,
                Role = u.Role,
                IsLocked = u.IsLocked,
                CreatedAt = u.CreatedAt,
                LockedAt = u.LockedAt,
                IsProtected = u.IsProtected,
                LastLoginDate = u.LastLoginDate
            }).ToList();

            return Ok(new PagedResult<UserResponseDto>
            {
                Items = items,
                Total = total,
                Page = page,
                Limit = limit
            });
        }

        /// <summary>
        /// Lấy thông tin chi tiết người dùng kèm lịch sử đăng ký sự kiện
        /// </summary>
        /// <param name="id">ID người dùng</param>
        [HttpGet("users/{id:int}")]
        [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserDetailDto>> GetUserById(int id)
        {
            var user = await _userRepository.GetUserByIdAsync(id);
            if (user == null)
                return NotFound(new { Message = "Người dùng không tồn tại." });

            var total = await _userRepository.GetUserAttendedEventsCountAsync(id);

            return Ok(new UserDetailDto
            {
                Id = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                Role = user.Role,
                IsLocked = user.IsLocked,
                CreatedAt = user.CreatedAt,
                LockedAt = user.LockedAt,
                IsProtected = user.IsProtected,
                LastLoginDate = user.LastLoginDate,
                TotalEventsAttended = total
            });
        }

        /// <summary>
        /// Tạo người dùng mới
        /// </summary>
        /// <remarks>
        /// Mật khẩu được hash bằng BCrypt trước khi lưu, không bao giờ trả ra response.
        ///
        /// Ví dụ request:
        ///
        ///     POST /api/admin/users
        ///     {
        ///         "userName": "johndoe",
        ///         "email": "john@example.com",
        ///         "password": "secret123",
        ///         "role": "user"
        ///     }
        /// </remarks>
        [HttpPost("users")]
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserResponseDto>> CreateUser([FromBody] AdminCreateUserDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (await _userRepository.IsUserNameExistsAsync(dto.UserName))
                return Conflict(new { Message = "Tên người dùng đã tồn tại." });

            if (await _userRepository.IsEmailExistsAsync(dto.Email))
                return Conflict(new { Message = "Email đã được sử dụng." });

            var newId = await _userRepository.CreateAdminUserAsync(dto.UserName, dto.Email, dto.Password, dto.Role);
            var created = await _userRepository.GetUserByIdAsync(newId);

            var userDto = new UserResponseDto
            {
                Id = created!.Id,
                UserName = created.UserName,
                Email = created.Email,
                Role = created.Role,
                IsLocked = created.IsLocked,
                CreatedAt = created.CreatedAt,
                LockedAt = created.LockedAt,
                IsProtected = created.IsProtected,
                LastLoginDate = created.LastLoginDate
            };

            return CreatedAtAction(nameof(GetUserById), new { id = newId }, userDto);
        }

        /// <summary>
        /// Cập nhật thông tin người dùng (partial update — chỉ gửi field cần sửa)
        /// </summary>
        /// <remarks>
        /// Ví dụ request (chỉ đổi email):
        ///
        ///     PUT /api/admin/users/5
        ///     {
        ///         "email": "newemail@example.com"
        ///     }
        /// </remarks>
        /// <param name="id">ID người dùng cần cập nhật</param>
        /// <param name="dto">Các trường cần cập nhật (bỏ trống field không muốn thay đổi)</param>
        [HttpPut("users/{id:int}")]
        [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserResponseDto>> UpdateUser(int id, [FromBody] AdminUpdateUserDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (id == GetCurrentUserId())
                return BadRequest(new { Message = "Không thể tự chỉnh sửa tài khoản của chính mình." });

            var user = await _userRepository.GetUserByIdAsync(id);
            if (user == null)
                return NotFound(new { Message = "Người dùng không tồn tại." });

            if (user.IsProtected)
                return BadRequest(new { Message = "Không thể chỉnh sửa tài khoản được bảo vệ." });

            if (dto.UserName != null && dto.UserName != user.UserName)
            {
                if (await _userRepository.IsUserNameExistsAsync(dto.UserName))
                    return Conflict(new { Message = "Tên người dùng đã tồn tại." });
            }

            if (dto.Email != null && dto.Email != user.Email)
            {
                if (await _userRepository.IsEmailExistsAsync(dto.Email, excludeUserId: id))
                    return Conflict(new { Message = "Email đã được sử dụng." });
            }

            var result = await _userRepository.AdminUpdateUserAsync(id, dto.UserName, dto.Email, dto.Role);
            if (!result)
                return BadRequest(new { Message = "Không thể cập nhật thông tin người dùng." });

            var updated = await _userRepository.GetUserByIdAsync(id);
            return Ok(new UserResponseDto
            {
                Id = updated!.Id,
                UserName = updated.UserName,
                Email = updated.Email,
                Role = updated.Role,
                IsLocked = updated.IsLocked,
                CreatedAt = updated.CreatedAt,
                LockedAt = updated.LockedAt,
                IsProtected = updated.IsProtected,
                LastLoginDate = updated.LastLoginDate
            });
        }

        /// <summary>
        /// Khóa tài khoản người dùng
        /// </summary>
        /// <param name="id">ID người dùng cần khóa</param>
        [HttpPut("users/{id:int}/lock")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> LockUser(int id)
        {
            if (id == GetCurrentUserId())
                return BadRequest(new { Message = "Không thể tự khóa tài khoản của chính mình." });

            var user = await _userRepository.GetUserByIdAsync(id);
            if (user == null)
                return NotFound(new { Message = "Người dùng không tồn tại." });

            if (user.IsProtected)
                return BadRequest(new { Message = "Không thể khóa tài khoản được bảo vệ." });

            if (user.IsLocked)
                return BadRequest(new { Message = "Tài khoản này đã bị khóa." });

            var result = await _userRepository.LockUserAsync(id);
            if (result)
                return Ok(new { Message = "Tài khoản đã bị khóa thành công." });

            return BadRequest(new { Message = "Không thể khóa tài khoản." });
        }

        /// <summary>
        /// Mở khóa tài khoản người dùng
        /// </summary>
        /// <param name="id">ID người dùng cần mở khóa</param>
        [HttpPut("users/{id:int}/unlock")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UnlockUser(int id)
        {
            var user = await _userRepository.GetUserByIdAsync(id);
            if (user == null)
                return NotFound(new { Message = "Người dùng không tồn tại." });

            if (user.IsProtected)
                return BadRequest(new { Message = "Không thể mở khóa tài khoản được bảo vệ." });

            if (!user.IsLocked)
                return BadRequest(new { Message = "Tài khoản này không bị khóa." });

            var result = await _userRepository.UnlockUserAsync(id);
            if (result)
                return Ok(new { Message = "Tài khoản đã được mở khóa thành công." });

            return BadRequest(new { Message = "Không thể mở khóa tài khoản." });
        }

        /// <summary>
        /// Xóa tài khoản người dùng
        /// </summary>
        /// <param name="id">ID người dùng cần xóa</param>
        [HttpDelete("users/{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteUser(int id)
        {
            if (id == GetCurrentUserId())
                return BadRequest(new { Message = "Không thể tự xóa tài khoản của chính mình." });

            var user = await _userRepository.GetUserByIdAsync(id);
            if (user == null)
                return NotFound(new { Message = "Người dùng không tồn tại." });

            if (user.IsProtected)
                return BadRequest(new { Message = "Không thể xóa tài khoản được bảo vệ." });

            var result = await _userRepository.DeleteUserAsync(id);
            if (result)
                return Ok(new { Message = "Tài khoản đã được xóa thành công." });

            return BadRequest(new { Message = "Không thể xóa tài khoản." });
        }

        // ─── Revenue Statistics ────────────────────────────────────────────

        /// <summary>
        /// Lấy danh sách sự kiện mà người dùng đã đăng ký tham gia (có phân trang)
        /// </summary>
        /// <param name="id">ID người dùng</param>
        /// <param name="page">Số trang (mặc định 1)</param>
        /// <param name="limit">Số bản ghi mỗi trang, tối đa 100 (mặc định 10)</param>
        [HttpGet("users/{id:int}/attended-events")]
        [ProducesResponseType(typeof(PagedResult<UserRegistrationHistoryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PagedResult<UserRegistrationHistoryDto>>> GetAttendedEvents(
            int id,
            [FromQuery] int page = 1,
            [FromQuery] int limit = 10)
        {
            if (page < 1) page = 1;
            if (limit < 1) limit = 10;
            if (limit > 100) limit = 100;

            var user = await _userRepository.GetUserByIdAsync(id);
            if (user == null)
                return NotFound(new { Message = "Người dùng không tồn tại." });

            var (items, total) = await _userRepository.GetUserAttendedEventsPagedAsync(id, page, limit);

            return Ok(new PagedResult<UserRegistrationHistoryDto>
            {
                Items = items,
                Total = total,
                Page = page,
                Limit = limit
            });
        }

        // ─── Revenue Statistics ────────────────────────────────────────────

        /// <summary>
        /// Lấy thống kê doanh thu tổng quát của tất cả sự kiện
        /// </summary>
        [HttpGet("statistics/revenue")]
        [ProducesResponseType(typeof(OverallRevenueDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<OverallRevenueDto>> GetOverallRevenue()
        {
            var revenue = await _statisticsRepository.GetOverallRevenueAsync();
            return Ok(revenue);
        }

        /// <summary>
        /// Lấy thống kê doanh thu của một sự kiện cụ thể
        /// </summary>
        /// <param name="id">ID sự kiện</param>
        [HttpGet("statistics/events/{id:int}/revenue")]
        [ProducesResponseType(typeof(RevenueStatisticsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<RevenueStatisticsDto>> GetEventRevenue(int id)
        {
            var revenue = await _statisticsRepository.GetEventRevenueAsync(id);
            if (revenue == null)
                return NotFound(new { Message = "Sự kiện không tồn tại." });

            return Ok(revenue);
        }

        /// <summary>
        /// Lấy thống kê chi tiết cho biểu đồ doanh thu
        /// </summary>
        [HttpGet("statistics/revenue-chart")]
        [ProducesResponseType(typeof(RevenueChartDto), StatusCodes.Status200OK)]
        public async Task<ActionResult<RevenueChartDto>> GetRevenueChartData()
        {
            var chartData = await _statisticsRepository.GetRevenueChartDataAsync();
            return Ok(chartData);
        }
    }
}

