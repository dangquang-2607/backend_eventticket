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
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                ?? throw new ArgumentNullException("DefaultConnection string is not configured.");
        }

        private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

        public async Task<UserAccount?> GetUserByUserNameAsync(string userName)
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT Id, UserName, PasswordHash, Salt, Role, Email, CreatedAt, IsProtected
                FROM UserAccounts
                WHERE UserName = @UserName";
            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { UserName = userName });
        }

        public async Task<UserAccount?> GetUserByIdAsync(int id)
        {
            using var connection = CreateConnection();
            var sql = "SELECT Id, UserName, PasswordHash, Salt, Role, Email, CreatedAt, PendingEmail, EmailChangeToken, IsLocked, LockedAt, IsProtected FROM UserAccounts WHERE Id = @Id";
            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { Id = id });
        }

        public async Task<int> RegisterUserAsync(string userName, string password, string email)
        {
            using var connection = CreateConnection();
            connection.Open();

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);

            var sql = @"
        INSERT INTO UserAccounts (UserName, PasswordHash, Salt, Role, Email)
        VALUES (@UserName, @PasswordHash, @Salt, @Role, @Email);
        SELECT CAST(SCOPE_IDENTITY() as int);";

            var id = await connection.ExecuteScalarAsync<int>(sql, new
            {
                UserName = userName,
                PasswordHash = passwordHash,
                Salt = "",
                Role = "user",
                Email = email
            });

            return id;
        }

        public async Task<UserAccount?> LoginAsync(string userName, string stringPassword)
        {
            var userAccount = await GetUserByUserNameAsync(userName);
            if (userAccount is null) return null;

            bool isValid = BCrypt.Net.BCrypt.Verify(stringPassword, userAccount.PasswordHash);

            return isValid ? userAccount : null;
        }

        public async Task<UserAccount?> GetUserByPendingEmailAsync(string pendingEmail)
        {
            using var connection = CreateConnection();
            var sql = "SELECT Id, UserName, PasswordHash, Salt, Role, Email, CreatedAt, PendingEmail, EmailChangeToken, IsLocked, LockedAt, IsProtected FROM UserAccounts WHERE PendingEmail = @PendingEmail";
            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { PendingEmail = pendingEmail });
        }
        public async Task<bool> UpdatePendingEmailAsync(int userId, string newEmail, string emailChangeToken)
        {
            using var connection = CreateConnection();
            var sql = @"
                UPDATE UserAccounts
                SET PendingEmail = @PendingEmail,
                    EmailChangeToken = @EmailChangeToken
                WHERE Id = @UserId";

            var affectedRows = await connection.ExecuteAsync(sql, new
            {
                UserId = userId,
                PendingEmail = newEmail,
                EmailChangeToken = emailChangeToken
            });
            return affectedRows > 0;
        }
        public async Task<bool> ConfirmEmailChangeAsync(int userId, string token)
        {
            using var connection = CreateConnection();
            var sql = @"
                UPDATE UserAccounts
                SET Email = PendingEmail,
                    PendingEmail = NULL,
                    EmailChangeToken = NULL
                WHERE Id = @UserId AND EmailChangeToken = @Token";

            var affectedRows = await connection.ExecuteAsync(sql, new
            {
                UserId = userId,
                Token = token
            });
            return affectedRows > 0;
        }
        public async Task<bool> UpdateUserAsync(UserAccount userAccount)
        {
            using var connection = CreateConnection();
            var sql = @"
                UPDATE UserAccounts
                SET UserName = @UserName,
                    PasswordHash = @PasswordHash,
                    Salt = @Salt,
                    Email = @Email,
                    Role = @Role,
                    PendingEmail = @PendingEmail,
                    EmailChangeToken = @EmailChangeToken
                WHERE Id = @Id";

            var affectedRows = await connection.ExecuteAsync(sql, userAccount);
            return affectedRows > 0;
        }

        public async Task<List<UserAccount>> GetAllUsersAsync()
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT Id, UserName, Email, Role, CreatedAt, IsLocked, LockedAt, IsProtected
                FROM UserAccounts
                WHERE Role = 'user'
                ORDER BY CreatedAt DESC";
            var result = await connection.QueryAsync<UserAccount>(sql);
            return result.ToList();
        }

        public async Task<bool> LockUserAsync(int userId)
        {
            using var connection = CreateConnection();
            var sql = @"
                UPDATE UserAccounts
                SET IsLocked = 1, LockedAt = @LockedAt
                WHERE Id = @UserId";

            var affectedRows = await connection.ExecuteAsync(sql, new
            {
                UserId = userId,
                LockedAt = DateTime.UtcNow
            });
            return affectedRows > 0;
        }

        public async Task<bool> UnlockUserAsync(int userId)
        {
            using var connection = CreateConnection();
            var sql = @"
                UPDATE UserAccounts
                SET IsLocked = 0, LockedAt = NULL
                WHERE Id = @UserId";

            var affectedRows = await connection.ExecuteAsync(sql, new { UserId = userId });
            return affectedRows > 0;
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            using var connection = CreateConnection();
            var sql = @"
                DELETE FROM UserAccounts
                WHERE Id = @UserId";

            var affectedRows = await connection.ExecuteAsync(sql, new { UserId = userId });
            return affectedRows > 0;
        }
    }
}
