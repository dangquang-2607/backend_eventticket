using Dapper;
using event_ticket.Models.DTOs.Statistics;
using event_ticket.Repositories.Interfaces;
using Microsoft.Data.SqlClient;
using System.Data;

namespace event_ticket.Repositories.Implementations
{
    public class StatisticsRepository : IStatisticsRepository
    {
        private readonly string _connectionString;

        public StatisticsRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                ?? throw new ArgumentNullException("DefaultConnection string is not configured.");
        }

        private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

        public async Task<OverallRevenueDto> GetOverallRevenueAsync()
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT 
                    e.Id AS EventId,
                    e.Title AS EventTitle,
                    SUM(tt.Price * tt.QuantitySold) AS TotalRevenue,
                    SUM(tt.QuantitySold) AS TotalTicketsSold
                FROM Events e
                LEFT JOIN TicketTypes tt ON e.Id = tt.EventId
                GROUP BY e.Id, e.Title
                ORDER BY e.CreatedAt DESC";

            var eventRevenues = (await connection.QueryAsync<RevenueStatisticsDto>(sql)).ToList();

            var overallRevenue = new OverallRevenueDto
            {
                TotalRevenue = eventRevenues.Sum(x => x.TotalRevenue),
                TotalTicketsSold = eventRevenues.Sum(x => x.TotalTicketsSold),
                TotalEvents = eventRevenues.Count,
                EventRevenues = eventRevenues
            };

            return overallRevenue;
        }

        public async Task<RevenueStatisticsDto?> GetEventRevenueAsync(int eventId)
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT 
                    e.Id AS EventId,
                    e.Title AS EventTitle,
                    ISNULL(SUM(tt.Price * tt.QuantitySold), 0) AS TotalRevenue,
                    ISNULL(SUM(tt.QuantitySold), 0) AS TotalTicketsSold
                FROM Events e
                LEFT JOIN TicketTypes tt ON e.Id = tt.EventId
                WHERE e.Id = @EventId
                GROUP BY e.Id, e.Title";

            return await connection.QueryFirstOrDefaultAsync<RevenueStatisticsDto>(sql, new { EventId = eventId });
        }
    }
}
