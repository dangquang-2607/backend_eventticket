using event_ticket.Models.DTOs.Auth;
using event_ticket.Repositories.Interfaces;
using event_ticket.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace event_ticket.Controllers.Auth
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IUserRepository _userRepository;
        private readonly JwtService _jwtService;

        public AuthController(IUserRepository userRepository, JwtService jwtService)
        {
            _userRepository = userRepository;
            _jwtService = jwtService;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterRequestModel request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var existingUser = await _userRepository.GetUserByUserNameAsync(request.UserName);
            if (existingUser != null)
            {
                return Conflict("Tên người dùng đã tồn tại.");
            }

            var userId = await _userRepository.RegisterUserAsync(request.UserName, request.Password, request.Email);
            return Ok(new { UserId = userId, Message = "Người dùng đã đăng ký thành công." });
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<LoginResponseModel>> Login([FromBody] LoginRequestModel request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = await _userRepository.GetUserByUserNameAsync(request.UserName);
            if (user != null && user.IsLocked)
            {
                return StatusCode(403, "Tài khoản của bạn đã bị khóa.");
            }

            var result = await _jwtService.Authenticate(request);
            if (result is null)
            {
                return Unauthorized("Tên người dùng hoặc mật khẩu không hợp lệ.");
            }
            return result;
        }
    }
}
