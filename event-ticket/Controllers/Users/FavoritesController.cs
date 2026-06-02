using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Data;
using event_ticket.Models.Entities;

namespace event_ticket.Controllers.Users
{
    [ApiController]
    [Route("api/favorites")]
    [Authorize]
    public class FavoritesController : ControllerBase
    {
        private readonly string _connectionString;

        public FavoritesController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                 ?? throw new ArgumentNullException("DefaultConnection string is not configured.");
        }

        private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

        [HttpPost("{eventId}")]
        public async Task<IActionResult> AddFavorite(int eventId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("ID người dùng không hợp lệ.");
            }

            using var connection = CreateConnection();
            // Check if already favorited
            var existsSql = "SELECT COUNT(1) FROM UserFavorites WHERE UserId = @UserId AND EventId = @EventId";
            var exists = await connection.ExecuteScalarAsync<int>(existsSql, new { UserId = userId, EventId = eventId });
            if (exists > 0)
            {
                return BadRequest(new { message = "Sự kiện này đã được thêm vào danh sách yêu thích." });
            }

            var insertSql = "INSERT INTO UserFavorites (UserId, EventId) VALUES (@UserId, @EventId)";
            await connection.ExecuteAsync(insertSql, new { UserId = userId, EventId = eventId });
            return Ok(new { message = "Đã thêm vào yêu thích thành công." });
        }

        [HttpDelete("{eventId}")]
        public async Task<IActionResult> RemoveFavorite(int eventId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("ID người dùng không hợp lệ.");
            }

            using var connection = CreateConnection();
            var deleteSql = "DELETE FROM UserFavorites WHERE UserId = @UserId AND EventId = @EventId";
            var rowsAffected = await connection.ExecuteAsync(deleteSql, new { UserId = userId, EventId = eventId });
            if (rowsAffected == 0)
            {
                return NotFound(new { message = "Sự kiện không nằm trong danh sách yêu thích." });
            }
            return Ok(new { message = "Đã xóa khỏi yêu thích thành công." });
        }

        [HttpGet]
        public async Task<IActionResult> GetFavorites()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("ID người dùng không hợp lệ.");
            }

            using var connection = CreateConnection();
            var sql = @"
                SELECT e.*
                FROM Events e
                INNER JOIN UserFavorites uf ON e.Id = uf.EventId
                WHERE uf.UserId = @UserId
                ORDER BY uf.CreatedAt DESC";
            var favorites = await connection.QueryAsync<Event>(sql, new { UserId = userId });
            return Ok(favorites);
        }

        [HttpGet("ids")]
        public async Task<IActionResult> GetFavoriteIds()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("ID người dùng không hợp lệ.");
            }

            using var connection = CreateConnection();
            var sql = "SELECT EventId FROM UserFavorites WHERE UserId = @UserId";
            var ids = await connection.QueryAsync<int>(sql, new { UserId = userId });
            return Ok(ids);
        }
    }
}
