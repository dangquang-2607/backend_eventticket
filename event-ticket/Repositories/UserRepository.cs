using Dapper;
using event_ticket.Models.Entities;
using Microsoft.Data.SqlClient;
using System.Data;

namespace event_ticket.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly string _connectionString;

        public UserRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

        public async Task<UserAccount?> GetUserByUserNameAsync(string userName)
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT Id, UserName, PasswordHash, Salt
                FROM UserAccounts
                WHERE UserName = @UserName";
            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { UserName = userName });
        }

        public async Task<UserAccount?> LoginAsync(string userName, string password)
        {
            var userAccount = await GetUserByUserNameAsync(userName);
            if (userAccount == null) return null;

            // Gọi trực tiếp ShaPasswordHasher thay vì qua hàm trung gian
            bool isValid = ShaPasswordHasher.VerifyPassword(password, userAccount.Salt, userAccount.PasswordHash);
            return isValid ? userAccount : null;
        }

        public async Task<int> RegisterUserAsync(string userName, string password)
        {
            using var connection = CreateConnection();

            string salt = Guid.NewGuid().ToString();
            string passwordHash = ShaPasswordHasher.HashPassword(password, salt);

            var sql = @"
                INSERT INTO UserAccounts (UserName, PasswordHash, Salt, Role) 
                VALUES (@UserName, @PasswordHash, @Salt, @Role);
                SELECT CAST(SCOPE_IDENTITY() as int);";

            var id = await connection.ExecuteScalarAsync<int>(sql, new
            {
                UserName = userName,
                PasswordHash = passwordHash,
                Salt = salt,
                Role = "user"
            });

            return id;
        }
    }
}
