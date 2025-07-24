using System.Security.Cryptography;
using System.Text;

public static class ShaPasswordHasher
{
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
}
