
using Microsoft.Data.SqlClient;
using System.Data;
using Dapper;
using event_ticket.Models.Entities;
namespace event_ticket.Repositories
{
    public class RegistrationRepository : IRegistrationRepository
    {
        private readonly string _connectionString;

        public RegistrationRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                ?? throw new ArgumentNullException("DefaultConnection string is not configured.");
        }

        private IDbConnection Connection => new SqlConnection(_connectionString);

        public async Task<int> AddRegistrationAsync(EventRegistration registration)
        {
            const string sql = @"
                INSERT INTO EventRegistrations (EventId, UserId, AttendeeEmail, RegistrationDate)
                VALUES (@EventId, @UserId, @AttendeeEmail, @RegistrationDate);
                SELECT CAST(SCOPE_IDENTITY() as int);";

            using var conn = Connection;
            var newId = await conn.ExecuteScalarAsync<int>(sql, new
            {
                registration.EventId,
                registration.UserId,
                registration.AttendeeEmail,
                registration.RegistrationDate
            });
            return newId;
        }

        public async Task<bool> IsUserRegisteredForEventAsync(int userId, int eventId)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM EventRegistrations
                WHERE UserId = @UserId AND EventId = @EventId";
            using var conn = Connection;
            var count = await conn.ExecuteScalarAsync<int>(sql, new { UserId = userId, EventId = eventId });
            return count > 0;
        }
    }
}