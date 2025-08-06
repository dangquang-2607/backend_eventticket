
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace event_ticket.Services
{
    public class TokenService : ITokenService
    {
        private readonly IConfiguration _configuration;
        private readonly string _jwtSecret;
        private readonly string _jwtIssuer;
        private readonly string _jwtAudience;
        private readonly int _tokenExpiryMinutes;

        public TokenService(IConfiguration configuration)
        {
            _configuration = configuration;
            _jwtSecret = _configuration["JwtConfig:Key"] ?? throw new ArgumentNullException("JWT Key is not configured.");
            _jwtIssuer = _configuration["JwtConfig:Issuer"] ?? throw new ArgumentNullException("JWT Issuer is not configured.");
            _jwtAudience = _configuration["JwtConfig:Audience"] ?? throw new ArgumentNullException("JWT Audience is not configured.");
            _tokenExpiryMinutes = _configuration.GetValue<int>("JwtConfig:TokenValidityMins", 60);
        }

        public string GenerateEmailChangeToken(int userId, string newEmail)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_jwtSecret);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim("NewEmail", newEmail),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                }),
                Issuer = _jwtIssuer,
                Audience = _jwtAudience,
                Expires = DateTime.UtcNow.AddMinutes(_tokenExpiryMinutes),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
        public (int? userId, string? newEmail) ValidateEmailChangeToken(string token)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_jwtSecret);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _jwtIssuer,
                ValidateAudience = true,
                ValidAudience = _jwtAudience,
                ClockSkew = TimeSpan.Zero,
                ValidateLifetime = true
            };

            // Tắt tính năng tự động ánh xạ claim để giữ nguyên tên claim ngắn gọn ("nameid")
            tokenHandler.MapInboundClaims = false;

            try
            {
                tokenHandler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;

                // Tìm kiếm claim 'nameid' và 'NewEmail'
                var userIdClaim = jwtToken.Claims.FirstOrDefault(x => x.Type == "nameid");
                var newEmailClaim = jwtToken.Claims.FirstOrDefault(x => x.Type == "NewEmail");

                if (userIdClaim is null || newEmailClaim is null || !int.TryParse(userIdClaim.Value, out int userId))
                {
                    return (null, null);
                }

                return (userId, newEmailClaim.Value);
            }
            catch
            {
                return (null, null);
            }
        }
    }
}
