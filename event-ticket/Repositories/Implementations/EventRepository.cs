using Dapper;
using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;
using Microsoft.Data.SqlClient;
using System.Data;

namespace event_ticket.Repositories.Implementations
{
    public class EventRepository : IEventRepository
    {
        private readonly string _connectionString;

        public EventRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                ?? throw new ArgumentNullException("DefaultConnection string is not configured.");
        }

        private IDbConnection Connection => new SqlConnection(_connectionString);

        public async Task<Event?> GetByIdAsync(int id)
        {
            const string sql = @"
            SELECT
                e.Id, e.Title, e.Description, e.Location, e.StartTime, e.EndTime, e.CreatedBy, e.CreatedAt, 
                e.UpdatedAt, e.Status, e.MaxAttendees, e.TicketPrice, e.RegisteredCount, e.IsRegistrationOpen,
                u.Id, u.UserName, u.Email, u.Role, u.CreatedAt
            FROM Events AS e
            INNER JOIN UserAccounts AS u ON e.CreatedBy = u.Id
            WHERE e.Id = @Id";

            using var conn = Connection;
            var result = await conn.QueryAsync<Event, UserAccount, Event>(
                sql,
                (ev, user) => {
                    ev.Creator = user;
                    return ev;
                },
                new { Id = id },
                splitOn: "Id"
            );
            return result.FirstOrDefault();
        }

        public async Task<IEnumerable<Event>> GetAllAsync()
        {
            const string sql = @"
            SELECT
                e.Id, e.Title, e.Description, e.Location, e.StartTime, e.EndTime, e.CreatedBy, e.CreatedAt,
                e.UpdatedAt, e.Status, e.MaxAttendees, e.TicketPrice, e.RegisteredCount, e.IsRegistrationOpen,
                u.Id, u.UserName, u.Email, u.Role, u.CreatedAt
            FROM Events AS e
            INNER JOIN UserAccounts AS u ON e.CreatedBy = u.Id";

            using var conn = Connection;
            var result = await conn.QueryAsync<Event, UserAccount, Event>(
                sql,
                (ev, user) => {
                    ev.Creator = user;
                    return ev;
                },
                splitOn: "Id"
            );
            return result;
        }

        public async Task<IEnumerable<Event>> GetByUserAsync(int userId)
        {
            const string sql = @"
            SELECT
                e.UpdatedAt, e.Status, e.MaxAttendees, e.TicketPrice, e.RegisteredCount, e.IsRegistrationOpen,
                e.Id, e.Title, e.Description, e.Location, e.StartTime, e.EndTime, e.CreatedBy, e.CreatedAt,
                u.Id, u.UserName, u.Email, u.Role, u.CreatedAt
            FROM Events AS e
            INNER JOIN UserAccounts AS u ON e.CreatedBy = u.Id
            WHERE e.CreatedBy = @UserId";

            using var conn = Connection;
            var result = await conn.QueryAsync<Event, UserAccount, Event>(
                sql,
                (ev, user) => {
                    ev.Creator = user;
                    return ev;
                },
                new { UserId = userId },
                splitOn: "Id"
            );
            return result;
        }
        public async Task<int> CreateAsync(Event @event)
        {
            const string sql = @"
                INSERT INTO Events (Title, Description, Location, StartTime, EndTime, CreatedBy, CreatedAt, Status, MaxAttendees, TicketPrice, RegisteredCount, IsRegistrationOpen)
                VALUES (@Title, @Description, @Location, @StartTime, @EndTime, @CreatedBy, @CreatedAt, @Status, @MaxAttendees, @TicketPrice, @RegisteredCount, @IsRegistrationOpen);
                SELECT CAST(SCOPE_IDENTITY() as int)";

            using var conn = Connection;
            var newId = await conn.ExecuteScalarAsync<int>(sql, new
            {
                @event.Title,
                @event.Description,
                @event.Location,
                @event.StartTime,
                @event.EndTime,
                @event.CreatedBy,
                CreatedAt = @event.CreatedAt == default ? DateTime.UtcNow : @event.CreatedAt,
                @event.Status,
                @event.MaxAttendees,
                @event.TicketPrice,
                @event.RegisteredCount,
                @event.IsRegistrationOpen
            });

            return newId;
        }
        public async Task<bool> UpdateAsync(Event @event)
        {
            const string sql = @"
                UPDATE Events SET
                    Title = @Title,
                    Description = @Description,
                    Location = @Location,
                    StartTime = @StartTime,
                    EndTime = @EndTime,
                    UpdatedAt = @UpdatedAt,
                    Status = @Status,
                    MaxAttendees = @MaxAttendees,
                    TicketPrice = @TicketPrice,
                    RegisteredCount = @RegisteredCount,
                    IsRegistrationOpen = @IsRegistrationOpen
                WHERE Id = @Id";
            using var conn = Connection;
            var rows = await conn.ExecuteAsync(sql, @event);
            return rows > 0;
        }
        public async Task<bool> DeleteAsync(int id)
        {
            const string sql = "DELETE FROM Events WHERE Id = @Id";
            using var conn = Connection;
            var rows = await conn.ExecuteAsync(sql, new { Id = id });
            return rows > 0;
        }
    }
}
