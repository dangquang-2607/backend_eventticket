using Microsoft.Data.SqlClient;
using System.Data;
using Dapper;
using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;

namespace event_ticket.Repositories.Implementations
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
            using var conn = Connection;
            conn.Open();
            using var transaction = conn.BeginTransaction();
            try
            {
                // Bước 1: Lấy giá vé của sự kiện
                const string getPriceSql = "SELECT TicketPrice FROM Events WHERE Id = @EventId";
                var price = await conn.ExecuteScalarAsync<decimal>(getPriceSql,
                    new { EventId = registration.EventId }, transaction);

                // Bước 2: Tạo đăng ký
                const string insertRegSql = @"
                    INSERT INTO EventRegistrations (EventId, UserId, RegistrationDate)
                    VALUES (@EventId, @UserId, @RegistrationDate);
                    SELECT CAST(SCOPE_IDENTITY() as int);";

                var newId = await conn.ExecuteScalarAsync<int>(insertRegSql, new
                {
                    registration.EventId,
                    registration.UserId,
                    registration.RegistrationDate
                }, transaction);

                if (newId > 0)
                {
                    // Bước 3: Tự động tạo hóa đơn
                    string invoiceCode = "STK-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + newId;
                    string paymentMethod = price > 0 ? "VietQR" : "Miễn phí";

                    const string insertInvoiceSql = @"
                        INSERT INTO Invoices (InvoiceCode, UserId, EventId, Amount, PaymentMethod, PaymentStatus, IssuedDate)
                        VALUES (@InvoiceCode, @UserId, @EventId, @Amount, @PaymentMethod, 'Success', @IssuedDate);";

                    await conn.ExecuteAsync(insertInvoiceSql, new
                    {
                        InvoiceCode = invoiceCode,
                        UserId = registration.UserId,
                        EventId = registration.EventId,
                        Amount = price,
                        PaymentMethod = paymentMethod,
                        IssuedDate = DateTime.UtcNow
                    }, transaction);
                }

                transaction.Commit();
                return newId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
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
        public async Task<EventRegistration?> GetRegistrationByIdAsync(int id)
        {
            const string sql = @"
                SELECT
                    er.Id, er.EventId, er.UserId, er.RegistrationDate,
                    e.Id, e.Title, e.Description, e.Location, e.StartTime, e.EndTime, e.CreatedBy, e.CreatedAt,
                    u.Id, u.UserName, u.Email, u.Role, u.CreatedAt
                FROM EventRegistrations AS er
                INNER JOIN Events AS e ON er.EventId = e.Id
                INNER JOIN UserAccounts AS u ON er.UserId = u.Id
                WHERE er.Id = @Id";

            using var conn = Connection;
            var result = await conn.QueryAsync<EventRegistration, Event, UserAccount, EventRegistration>(
                sql,
                (registration, ev, user) =>
                {
                    registration.Event = ev;
                    registration.UserAccount = user;
                    return registration;
                },
                new { Id = id },
                splitOn: "Id,Id"
            );
            return result.FirstOrDefault();
        }
        public async Task<bool> DeleteRegistrationAsync(int id)
        {
            using var conn = Connection;
            // Get event details to delete invoice as well
            const string getRegSql = "SELECT EventId, UserId FROM EventRegistrations WHERE Id = @Id";
            var reg = await conn.QueryFirstOrDefaultAsync(getRegSql, new { Id = id });
            if (reg != null)
            {
                const string deleteInvoiceSql = "DELETE FROM Invoices WHERE EventId = @EventId AND UserId = @UserId";
                await conn.ExecuteAsync(deleteInvoiceSql, new { EventId = reg.EventId, UserId = reg.UserId });
            }

            const string sql = "DELETE FROM EventRegistrations WHERE Id = @Id";
            var rowsAffected = await conn.ExecuteAsync(sql, new { Id = id });
            return rowsAffected > 0;
        }
        public async Task<IEnumerable<EventRegistration>> GetRegistrationsByEventIdAsync(int eventId)
        {
            const string sql = @"
        SELECT
            er.Id, er.EventId, er.UserId, er.RegistrationDate,
            u.Id, u.UserName, u.Email, u.Role, u.CreatedAt
        FROM EventRegistrations AS er
        INNER JOIN UserAccounts AS u ON er.UserId = u.Id
        WHERE er.EventId = @EventId";

            using var conn = Connection;
            var result = await conn.QueryAsync<EventRegistration, UserAccount, EventRegistration>(
                sql,
                (registration, user) =>
                {
                    registration.UserAccount = user;
                    return registration;
                },
                new { EventId = eventId },
                splitOn: "Id"
            );

            return result;
        }
    }
}
