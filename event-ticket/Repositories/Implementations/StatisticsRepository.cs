using Dapper;
using event_ticket.Models.DTOs.Statistics;
using event_ticket.Repositories.Interfaces;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Collections.Generic;
using System;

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

        public async Task<RevenueChartDto> GetRevenueChartDataAsync()
        {
            using var connection = CreateConnection();
            
            // 1. Lấy thông tin tổng quan
            var summarySql = @"
                SELECT 
                    ISNULL(SUM(Amount), 0) AS TotalRevenue
                FROM Invoices 
                WHERE PaymentStatus = 'Success';
                
                SELECT 
                    ISNULL(SUM(QuantitySold), 0) AS TotalTicketsSold
                FROM TicketTypes;
                
                SELECT 
                    COUNT(1) AS TotalEvents
                FROM Events;";

            using var multi = await connection.QueryMultipleAsync(summarySql);
            decimal totalRevenue = await multi.ReadFirstAsync<decimal>();
            int totalTicketsSold = await multi.ReadFirstAsync<int>();
            int totalEvents = await multi.ReadFirstAsync<int>();

            // 2. Doanh thu theo ngày trong 30 ngày qua
            var dailySql = @"
                SELECT 
                    CONVERT(VARCHAR(10), IssuedDate, 120) AS Date,
                    SUM(Amount) AS Revenue,
                    COUNT(1) AS TicketsSold
                FROM Invoices
                WHERE PaymentStatus = 'Success' 
                  AND IssuedDate >= DATEADD(day, -30, GETDATE())
                GROUP BY CONVERT(VARCHAR(10), IssuedDate, 120)
                ORDER BY Date ASC";
            
            var dailyData = (await connection.QueryAsync<DailyRevenueDto>(dailySql)).ToList();

            // Lấp đầy các ngày không có doanh thu để biểu đồ hiển thị liên tục
            var dailyDict = dailyData.ToDictionary(x => x.Date, x => x);
            var completedDailyList = new List<DailyRevenueDto>();
            for (int i = 29; i >= 0; i--)
            {
                var dateStr = DateTime.UtcNow.AddDays(-i).ToString("yyyy-MM-dd");
                if (dailyDict.TryGetValue(dateStr, out var d))
                {
                    completedDailyList.Add(d);
                }
                else
                {
                    completedDailyList.Add(new DailyRevenueDto
                    {
                        Date = dateStr,
                        Revenue = 0,
                        TicketsSold = 0
                    });
                }
            }

            // 3. Doanh thu theo loại vé
            var typeSql = @"
                SELECT 
                    Name AS TicketTypeName,
                    ISNULL(SUM(QuantitySold), 0) AS QuantitySold,
                    ISNULL(SUM(QuantitySold * Price), 0) AS Revenue
                FROM TicketTypes
                GROUP BY Name";
            
            var typeData = (await connection.QueryAsync<TicketTypeRevenueDto>(typeSql)).ToList();

            // 4. Doanh thu theo sự kiện
            var eventSql = @"
                SELECT 
                    e.Title AS EventTitle,
                    ISNULL(SUM(tt.QuantitySold), 0) AS QuantitySold,
                    ISNULL(SUM(tt.QuantitySold * tt.Price), 0) AS Revenue
                FROM Events e
                INNER JOIN TicketTypes tt ON e.Id = tt.EventId
                GROUP BY e.Id, e.Title";
            
            var eventData = (await connection.QueryAsync<EventRevenueDto>(eventSql)).ToList();

            return new RevenueChartDto
            {
                TotalRevenue = totalRevenue,
                TotalTicketsSold = totalTicketsSold,
                TotalEvents = totalEvents,
                DailyRevenue = completedDailyList,
                RevenueByTicketType = typeData,
                RevenueByEvent = eventData
            };
        }
    }
}
