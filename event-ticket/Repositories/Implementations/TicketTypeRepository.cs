using Dapper;
using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;
using Microsoft.Data.SqlClient;
using System.Data;

namespace event_ticket.Repositories.Implementations
{
    public class TicketTypeRepository : ITicketTypeRepository
    {
        private readonly string _connectionString;

        public TicketTypeRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                ?? throw new ArgumentNullException("DefaultConnection string is not configured.");
        }

        private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

        public async Task<List<TicketType>> GetTicketTypesByEventIdAsync(int eventId)
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT Id, Name, Description, Price, Quantity, QuantitySold, EventId, CreatedAt, UpdatedAt, StartSaleDate, EndSaleDate, IsActive
                FROM TicketTypes
                WHERE EventId = @EventId
                ORDER BY CreatedAt DESC";
            var result = await connection.QueryAsync<TicketType>(sql, new { EventId = eventId });
            return result.ToList();
        }

        public async Task<TicketType?> GetTicketTypeByIdAsync(int id)
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT Id, Name, Description, Price, Quantity, QuantitySold, EventId, CreatedAt, UpdatedAt, StartSaleDate, EndSaleDate, IsActive
                FROM TicketTypes
                WHERE Id = @Id";
            return await connection.QueryFirstOrDefaultAsync<TicketType>(sql, new { Id = id });
        }

        public async Task<int> CreateTicketTypeAsync(TicketType ticketType)
        {
            using var connection = CreateConnection();
            var sql = @"
                INSERT INTO TicketTypes (Name, Description, Price, Quantity, QuantitySold, EventId, CreatedAt, StartSaleDate, EndSaleDate, IsActive)
                VALUES (@Name, @Description, @Price, @Quantity, @QuantitySold, @EventId, @CreatedAt, @StartSaleDate, @EndSaleDate, @IsActive);
                SELECT CAST(SCOPE_IDENTITY() as int);";
            
            var id = await connection.ExecuteScalarAsync<int>(sql, new
            {
                ticketType.Name,
                ticketType.Description,
                ticketType.Price,
                ticketType.Quantity,
                ticketType.QuantitySold,
                ticketType.EventId,
                CreatedAt = DateTime.UtcNow,
                ticketType.StartSaleDate,
                ticketType.EndSaleDate,
                ticketType.IsActive
            });
            return id;
        }

        public async Task<bool> UpdateTicketTypeAsync(TicketType ticketType)
        {
            using var connection = CreateConnection();
            var sql = @"
                UPDATE TicketTypes
                SET Name = @Name,
                    Description = @Description,
                    Price = @Price,
                    Quantity = @Quantity,
                    QuantitySold = @QuantitySold,
                    UpdatedAt = @UpdatedAt,
                    StartSaleDate = @StartSaleDate,
                    EndSaleDate = @EndSaleDate,
                    IsActive = @IsActive
                WHERE Id = @Id";
            
            var affectedRows = await connection.ExecuteAsync(sql, new
            {
                ticketType.Name,
                ticketType.Description,
                ticketType.Price,
                ticketType.Quantity,
                ticketType.QuantitySold,
                UpdatedAt = DateTime.UtcNow,
                ticketType.StartSaleDate,
                ticketType.EndSaleDate,
                ticketType.IsActive,
                ticketType.Id
            });
            return affectedRows > 0;
        }

        public async Task<bool> DeleteTicketTypeAsync(int id)
        {
            using var connection = CreateConnection();
            var sql = "DELETE FROM TicketTypes WHERE Id = @Id";
            var affectedRows = await connection.ExecuteAsync(sql, new { Id = id });
            return affectedRows > 0;
        }

        public async Task<List<TicketType>> GetAllTicketTypesAsync()
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT Id, Name, Description, Price, Quantity, QuantitySold, EventId, CreatedAt, UpdatedAt, StartSaleDate, EndSaleDate, IsActive
                FROM TicketTypes
                ORDER BY EventId, CreatedAt DESC";
            var result = await connection.QueryAsync<TicketType>(sql);
            return result.ToList();
        }
    }
}
