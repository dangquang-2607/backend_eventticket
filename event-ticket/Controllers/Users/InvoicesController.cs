using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Data;
using event_ticket.Models.DTOs.Users;

namespace event_ticket.Controllers.Users
{
    [ApiController]
    [Route("api/invoices")]
    [Authorize]
    public class InvoicesController : ControllerBase
    {
        private readonly string _connectionString;

        public InvoicesController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                 ?? throw new ArgumentNullException("DefaultConnection string is not configured.");
        }

        private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

        [HttpGet]
        public async Task<IActionResult> GetMyInvoices()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("ID người dùng không hợp lệ.");
            }

            using var connection = CreateConnection();
            var sql = @"
                SELECT 
                    i.Id,
                    i.InvoiceCode,
                    i.Amount,
                    i.PaymentMethod,
                    i.PaymentStatus,
                    i.IssuedDate,
                    e.Title AS EventTitle,
                    e.Location AS EventLocation,
                    e.StartTime AS EventStartTime
                FROM Invoices i
                INNER JOIN Events e ON i.EventId = e.Id
                WHERE i.UserId = @UserId
                ORDER BY i.IssuedDate DESC";
            var invoices = await connection.QueryAsync<InvoiceDto>(sql, new { UserId = userId });
            return Ok(invoices);
        }
    }
}
