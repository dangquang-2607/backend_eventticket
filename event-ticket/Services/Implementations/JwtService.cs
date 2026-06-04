using event_ticket.Models.DTOs.Auth;
using event_ticket.Repositories.Interfaces;
using event_ticket.Utilities;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net;

namespace event_ticket.Services.Implementations
{
    public class JwtService
    {
        private readonly IConfiguration _configuration;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<JwtService> _logger;
        
        public JwtService(IConfiguration configuration, IUserRepository userRepository, ILogger<JwtService> logger)
        {
            _configuration = configuration;
            _userRepository = userRepository;
            _logger = logger;
        }
        public async Task<LoginResponseModel?> Authenticate(LoginRequestModel request)
        {
            if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
            {
                _logger.LogWarning("Login attempt with empty username or password");
                return null;
            }

            var userAccount = await _userRepository.GetUserByUserNameAsync(request.UserName);
            if (userAccount == null)
            {
                _logger.LogWarning($"User not found: {request.UserName}");
                return null;
            }

            _logger.LogInformation($"User found: {request.UserName}, PasswordHash starts with: {userAccount.PasswordHash.Substring(0, Math.Min(10, userAccount.PasswordHash.Length))}");

            // Check if password is valid (support both BCrypt and SHA256 hashing)
            bool isPasswordValid = false;
            
            // Check if it's BCrypt hash (starts with $2a$, $2b$, $2y$, or $2x$)
            if (userAccount.PasswordHash.StartsWith("$2a$") || 
                userAccount.PasswordHash.StartsWith("$2b$") || 
                userAccount.PasswordHash.StartsWith("$2y$") || 
                userAccount.PasswordHash.StartsWith("$2x$"))
            {
                _logger.LogInformation("Using BCrypt verification");
                isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, userAccount.PasswordHash);
            }
            else
            {
                // Legacy SHA256 hashing
                _logger.LogInformation("Using SHA256 verification");
                isPasswordValid = ShaPasswordHasher.VerifyPassword(request.Password, userAccount.Salt, userAccount.PasswordHash);
            }

            if (!isPasswordValid)
            {
                _logger.LogWarning($"Password verification failed for user: {request.UserName}");
                return null;
            }

            if (userAccount.IsLocked)
            {
                _logger.LogWarning($"Login attempt on locked account: {request.UserName}");
                return null;
            }

            _logger.LogInformation($"User {request.UserName} authenticated successfully");

            // Cập nhật thời gian đăng nhập cuối
            await _userRepository.UpdateLastLoginDateAsync(userAccount.Id);

            var issuer = _configuration["JwtConfig:Issuer"];
            var audience = _configuration["JwtConfig:Audience"];
            var key = _configuration["JwtConfig:Key"] ?? throw new InvalidOperationException("JwtConfig:Key is not configured");
            var tokenValidityMins = _configuration.GetValue<int>("JwtConfig:TokenValidityMins");
            var tokenExpiry = DateTime.UtcNow.AddMinutes(tokenValidityMins);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userAccount.Id.ToString()),
                new Claim(ClaimTypes.Name, userAccount.UserName),
                new Claim(ClaimTypes.Role, userAccount.Role),
                new Claim(ClaimTypes.Email, userAccount.Email)
            };
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = tokenExpiry,
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                    SecurityAlgorithms.HmacSha512Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            var accessToken = tokenHandler.WriteToken(token);

            return new LoginResponseModel
            {
                AccessToken = accessToken,
                UserName = userAccount.UserName,
                ExpiresIn = tokenValidityMins * 60,
                Role = userAccount.Role,
                Email = userAccount.Email
            };
        }
    }
}
