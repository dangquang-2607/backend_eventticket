using System.Security.Cryptography;
using System.Text;

namespace event_ticket.Utilities
{
    public static class ShaPasswordHasher
    {
        private const int SaltSize = 16;
        public static string HashPassword(string password, string salt)
        {
            using var sha256 = SHA256.Create();
            var combined = Encoding.UTF8.GetBytes(password + salt);
            var hash = sha256.ComputeHash(combined);
            return Convert.ToBase64String(hash);
        }

        public static bool VerifyPassword(string password, string salt, string storedHash)
        {
            var hash = HashPassword(password, salt);
            return hash == storedHash;
        }
        public static string GenerateSalt()
        {
            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }
            return Convert.ToBase64String(salt);
        }
    }
}
