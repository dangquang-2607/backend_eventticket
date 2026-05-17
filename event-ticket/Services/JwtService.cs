
using event_ticket.Models.Auth;
using event_ticket.Repositories;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net;
namespace event_ticket.Services
{
    public class JwtService
    {
        private readonly IConfiguration _configuration;
        private readonly IUserRepository _userRepository;
        public JwtService(IConfiguration configuration, IUserRepository userRepository)
        {
            _configuration = configuration;
            _userRepository = userRepository;
        }
        public async Task<LoginResponseModel?> Authenticate(LoginRequestModel request)
        {
            if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
                return null;

            var userAccount = await _userRepository.GetUserByUserNameAsync(request.UserName);
            if (userAccount == null)
            {
                return null;
            }

            // Check if password is valid (support both BCrypt and SHA256 hashing)
            bool isPasswordValid = false;
            
            // Check if it's BCrypt hash (starts with $2a$, $2b$, $2y$, or $2x$)
            if (userAccount.PasswordHash.StartsWith("$2a$") || 
                userAccount.PasswordHash.StartsWith("$2b$") || 
                userAccount.PasswordHash.StartsWith("$2y$") || 
                userAccount.PasswordHash.StartsWith("$2x$"))
            {
                isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, userAccount.PasswordHash);
            }
            else
            {
                // Legacy SHA256 hashing
                isPasswordValid = ShaPasswordHasher.VerifyPassword(request.Password, userAccount.Salt, userAccount.PasswordHash);
            }

            if (!isPasswordValid)
            {
                return null;
            }

            var issuer = _configuration["JwtConfig:Issuer"];
            var audience = _configuration["JwtConfig:Audience"];
            var key = _configuration["JwtConfig:Key"];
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
          
