using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace event_ticket.Repositories.Implementations
{
    public class CouponRepository : ICouponRepository
    {
        private readonly string _connectionString;

        public CouponRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                ?? throw new ArgumentNullException("DefaultConnection string is not configured.");
        }

        private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

        public async Task<Coupon?> GetByCodeAsync(string code)
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT Id, Code, DiscountType, Value, MaxDiscountAmount, MinOrderAmount, StartDate, EndDate, UsageLimit, UsageCount, IsActive, CreatedAt
                FROM Coupons
                WHERE Code = @Code";
            return await connection.QueryFirstOrDefaultAsync<Coupon>(sql, new { Code = code });
        }

        public async Task<bool> IncrementUsageCountAsync(int couponId)
        {
            using var connection = CreateConnection();
            var sql = @"
                UPDATE Coupons
                SET UsageCount = UsageCount + 1
                WHERE Id = @Id";
            var affectedRows = await connection.ExecuteAsync(sql, new { Id = couponId });
            return affectedRows > 0;
        }

        public async Task<IEnumerable<Coupon>> GetAllAsync()
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT Id, Code, DiscountType, Value, MaxDiscountAmount, MinOrderAmount, StartDate, EndDate, UsageLimit, UsageCount, IsActive, CreatedAt
                FROM Coupons
                ORDER BY CreatedAt DESC";
            return await connection.QueryAsync<Coupon>(sql);
        }

        public async Task<Coupon?> GetByIdAsync(int id)
        {
            using var connection = CreateConnection();
            var sql = @"
                SELECT Id, Code, DiscountType, Value, MaxDiscountAmount, MinOrderAmount, StartDate, EndDate, UsageLimit, UsageCount, IsActive, CreatedAt
                FROM Coupons
                WHERE Id = @Id";
            return await connection.QueryFirstOrDefaultAsync<Coupon>(sql, new { Id = id });
        }

        public async Task<int> CreateAsync(Coupon coupon)
        {
            using var connection = CreateConnection();
            var sql = @"
                INSERT INTO Coupons (Code, DiscountType, Value, MaxDiscountAmount, MinOrderAmount, StartDate, EndDate, UsageLimit, UsageCount, IsActive, CreatedAt)
                VALUES (@Code, @DiscountType, @Value, @MaxDiscountAmount, @MinOrderAmount, @StartDate, @EndDate, @UsageLimit, @UsageCount, @IsActive, @CreatedAt);
                SELECT CAST(SCOPE_IDENTITY() as int);";
            return await connection.QuerySingleAsync<int>(sql, coupon);
        }

        public async Task<bool> UpdateAsync(Coupon coupon)
        {
            using var connection = CreateConnection();
            var sql = @"
                UPDATE Coupons
                SET Code = @Code,
                    DiscountType = @DiscountType,
                    Value = @Value,
                    MaxDiscountAmount = @MaxDiscountAmount,
                    MinOrderAmount = @MinOrderAmount,
                    StartDate = @StartDate,
                    EndDate = @EndDate,
                    UsageLimit = @UsageLimit,
                    UsageCount = @UsageCount,
                    IsActive = @IsActive
                WHERE Id = @Id";
            var affectedRows = await connection.ExecuteAsync(sql, coupon);
            return affectedRows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = CreateConnection();
            var sql = @"
                DELETE FROM Coupons
                WHERE Id = @Id";
            var affectedRows = await connection.ExecuteAsync(sql, new { Id = id });
            return affectedRows > 0;
        }
    }
}
