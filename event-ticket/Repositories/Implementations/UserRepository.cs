using Dapper;
using event_ticket.Models.DTOs.Users;
using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;
using Microsoft.Data.SqlClient;
using System.Data;

namespace event_ticket.Repositories.Implementations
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
                SELECT Id, UserName, PasswordHash, Salt, Role, Email, CreatedAt, IsLocked, LockedAt, IsProtected, LastLoginDate
                FROM UserAccounts
                WHERE UserName = @UserName";
            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { UserName = userName });
        }

        public async Task<UserAccount?> GetUserByIdAsync(int id)
        {
            using var connection = CreateConnection();
            var sql = "SELECT Id, UserName, PasswordHash, Salt, Role, Email, CreatedAt, PendingEmail, EmailChangeToken, IsLocked, LockedAt, IsProtected, LastLoginDate FROM UserAccounts WHERE Id = @Id";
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
                SELECT Id, UserName, Email, Role, CreatedAt, IsLocked, LockedAt, IsProtected, LastLoginDate
                FROM UserAccounts
                WHERE Role = 'user'
                ORDER BY CreatedAt DESC";
            var result = await connection.QueryAsync<UserAccount>(sql);
            return result.ToList();
        }

        public async Task<bool> UpdateLastLoginDateAsync(int userId)
        {
            using var connection = CreateConnection();
            var sql = @"
                UPDATE UserAccounts
                SET LastLoginDate = @LastLoginDate
                WHERE Id = @UserId";
            var affected = await connection.ExecuteAsync(sql, new
            {
                UserId = userId,
                LastLoginDate = DateTime.UtcNow
            });
            return affected > 0;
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

        public async Task<(List<UserAccount> Users, int Total)> GetUsersPagedAsync(string? search, string? role, bool? isLocked, int page, int limit)
        {
            using var connection = CreateConnection();

            var conditions = new List<string>();
            var parameters = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(search))
            {
                conditions.Add("(UserName LIKE @Search OR Email LIKE @Search)");
                parameters.Add("Search", $"%{search}%");
            }
            if (!string.IsNullOrWhiteSpace(role))
            {
                conditions.Add("Role = @Role");
                parameters.Add("Role", role);
            }
            if (isLocked.HasValue)
            {
                conditions.Add("IsLocked = @IsLocked");
                parameters.Add("IsLocked", isLocked.Value ? 1 : 0);
            }

            var where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : string.Empty;

            var countSql = $"SELECT COUNT(*) FROM UserAccounts {where}";
            var total = await connection.ExecuteScalarAsync<int>(countSql, parameters);

            var offset = (page - 1) * limit;
            parameters.Add("Offset", offset);
            parameters.Add("Limit", limit);

            var dataSql = $@"
                SELECT Id, UserName, Email, Role, CreatedAt, IsLocked, LockedAt, IsProtected, LastLoginDate
                FROM UserAccounts
                {where}
                ORDER BY CreatedAt DESC
                OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY";

            var users = (await connection.QueryAsync<UserAccount>(dataSql, parameters)).ToList();
            return (users, total);
        }

        public async Task<bool> IsUserNameExistsAsync(string userName)
        {
            using var connection = CreateConnection();
            var sql = "SELECT COUNT(1) FROM UserAccounts WHERE UserName = @UserName";
            var count = await connection.ExecuteScalarAsync<int>(sql, new { UserName = userName });
            return count > 0;
        }

        public async Task<bool> IsEmailExistsAsync(string email, int? excludeUserId = null)
        {
            using var connection = CreateConnection();
            var sql = excludeUserId.HasValue
                ? "SELECT COUNT(1) FROM UserAccounts WHERE Email = @Email AND Id != @ExcludeUserId"
                : "SELECT COUNT(1) FROM UserAccounts WHERE Email = @Email";
            var count = await connection.ExecuteScalarAsync<int>(sql, new { Email = email, ExcludeUserId = excludeUserId });
            return count > 0;
        }

        public async Task<int> CreateAdminUserAsync(string userName, string email, string password, string role)
        {
            using var connection = CreateConnection();
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
            var sql = @"
                INSERT INTO UserAccounts (UserName, PasswordHash, Salt, Role, Email)
                VALUES (@UserName, @PasswordHash, @Salt, @Role, @Email);
                SELECT CAST(SCOPE_IDENTITY() as int);";

            return await connection.ExecuteScalarAsync<int>(sql, new
            {
                UserName = userName,
                PasswordHash = passwordHash,
                Salt = "",
                Role = role,
                Email = email
            });
        }

        public async Task<bool> AdminUpdateUserAsync(int id, string? userName, string? email, string? role)
        {
            using var connection = CreateConnection();

            var setClauses = new List<string>();
            var parameters = new DynamicParameters();
            parameters.Add("Id", id);

            if (userName != null)
            {
                setClauses.Add("UserName = @UserName");
                parameters.Add("UserName", userName);
            }
            if (email != null)
            {
                setClauses.Add("Email = @Email");
                parameters.Add("Email", email);
            }
            if (role != null)
            {
                setClauses.Add("Role = @Role");
                parameters.Add("Role", role);
            }

            if (setClauses.Count == 0) return true;

            var sql = $"UPDATE UserAccounts SET {string.Join(", ", setClauses)} WHERE Id = @Id";
            var affected = await connection.ExecuteAsync(sql, parameters);
            return affected > 0;
        }

        public async Task<List<UserRegistrationHistoryDto>> GetUserRegistrationHistoryAsync(int userId)
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT
                    er.Id AS RegistrationId,
                    er.EventId,
                    e.Title AS EventTitle,
                    e.Location AS EventLocation,
                    e.StartTime AS EventStartTime,
                    e.EndTime AS EventEndTime,
                    e.Status AS EventStatus,
                    er.RegistrationDate,
                    er.FirstName,
                    er.LastName,
                    er.PhoneNumber,
                    er.ContactEmail,
                    er.IdentityCard,
                    er.Nationality,
                    er.Country,
                    er.City,
                    er.Gender,
                    er.BirthDate
                FROM EventRegistrations er
                INNER JOIN Events e ON er.EventId = e.Id
                WHERE er.UserId = @UserId
                ORDER BY er.RegistrationDate DESC";

            var result = await connection.QueryAsync<UserRegistrationHistoryDto>(sql, new { UserId = userId });
            return result.ToList();
        }

        public async Task<int> GetUserAttendedEventsCountAsync(int userId)
        {
            using var connection = CreateConnection();
            var sql = "SELECT COUNT(*) FROM EventRegistrations WHERE UserId = @UserId";
            return await connection.ExecuteScalarAsync<int>(sql, new { UserId = userId });
        }

        public async Task<(List<UserRegistrationHistoryDto> Items, int Total)> GetUserAttendedEventsPagedAsync(int userId, int page, int limit)
        {
            using var connection = CreateConnection();

            var countSql = "SELECT COUNT(*) FROM EventRegistrations WHERE UserId = @UserId";
            var total = await connection.ExecuteScalarAsync<int>(countSql, new { UserId = userId });

            var offset = (page - 1) * limit;
            var dataSql = @"
                SELECT
                    er.Id AS RegistrationId,
                    er.EventId,
                    e.Title AS EventTitle,
                    e.Location AS EventLocation,
                    e.StartTime AS EventStartTime,
                    e.EndTime AS EventEndTime,
                    e.Status AS EventStatus,
                    er.RegistrationDate,
                    er.FirstName,
                    er.LastName,
                    er.PhoneNumber,
                    er.ContactEmail,
                    er.IdentityCard,
                    er.Nationality,
                    er.Country,
                    er.City,
                    er.Gender,
                    er.BirthDate
                FROM EventRegistrations er
                INNER JOIN Events e ON er.EventId = e.Id
                WHERE er.UserId = @UserId
                ORDER BY er.RegistrationDate DESC
                OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY";

            var items = (await connection.QueryAsync<UserRegistrationHistoryDto>(dataSql, new
            {
                UserId = userId,
                Offset = offset,
                Limit = limit
            })).ToList();

            return (items, total);
        }
    }
}
