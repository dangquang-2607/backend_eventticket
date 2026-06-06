using Microsoft.Data.SqlClient;
using System.Data;
using Dapper;
using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;
using event_ticket.Models.DTOs.Registrations;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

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
                    INSERT INTO EventRegistrations (EventId, UserId, RegistrationDate, Quantity, Status)
                    VALUES (@EventId, @UserId, @RegistrationDate, 1, 'Registered');
                    SELECT CAST(SCOPE_IDENTITY() as int);";
 
                var newId = await conn.ExecuteScalarAsync<int>(insertRegSql, new
                {
                    registration.EventId,
                    registration.UserId,
                    registration.RegistrationDate
                }, transaction);
 
                if (newId > 0)
                {
                    // Cập nhật RegisteredCount trong Events
                    const string updateEventCountSql = @"
                        UPDATE Events
                        SET RegisteredCount = RegisteredCount + 1
                        WHERE Id = @EventId";
                    await conn.ExecuteAsync(updateEventCountSql, new { EventId = registration.EventId }, transaction);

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

        public async Task<int?> GetRegistrationIdAsync(int userId, int eventId)
        {
            const string sql = @"
                SELECT TOP 1 Id
                FROM EventRegistrations
                WHERE UserId = @UserId AND EventId = @EventId";
            using var conn = Connection;
            var id = await conn.ExecuteScalarAsync<int?>(sql, new { UserId = userId, EventId = eventId });
            return id;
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
            conn.Open();
            using var transaction = conn.BeginTransaction();
            try
            {
                // Get event details to delete invoice as well
                const string getRegSql = "SELECT EventId, UserId, Quantity FROM EventRegistrations WHERE Id = @Id";
                var reg = await conn.QueryFirstOrDefaultAsync<dynamic>(getRegSql, new { Id = id }, transaction);
                if (reg != null)
                {
                    int quantity = reg.Quantity ?? 1;
                    int eventId = reg.EventId;
                    int userId = reg.UserId;

                    const string deleteInvoiceSql = "DELETE FROM Invoices WHERE EventId = @EventId AND UserId = @UserId";
                    await conn.ExecuteAsync(deleteInvoiceSql, new { EventId = eventId, UserId = userId }, transaction);

                    // Decrement RegisteredCount in Events
                    const string updateEventCountSql = @"
                        UPDATE Events
                        SET RegisteredCount = CASE WHEN RegisteredCount >= @Quantity THEN RegisteredCount - @Quantity ELSE 0 END
                        WHERE Id = @EventId";
                    await conn.ExecuteAsync(updateEventCountSql, new { EventId = eventId, Quantity = quantity }, transaction);

                    // Decrement QuantitySold in TicketTypes if checkout details exist
                    const string getDetailsSql = "SELECT TicketTypeId, Quantity FROM RegistrationTicketDetails WHERE RegistrationId = @RegistrationId";
                    var details = await conn.QueryAsync<dynamic>(getDetailsSql, new { RegistrationId = id }, transaction);
                    foreach (var detail in details)
                    {
                        const string updateSoldSql = @"
                            UPDATE TicketTypes
                            SET QuantitySold = CASE WHEN QuantitySold >= @Quantity THEN QuantitySold - @Quantity ELSE 0 END,
                                UpdatedAt = @UpdatedAt
                            WHERE Id = @TicketTypeId;";
                        await conn.ExecuteAsync(updateSoldSql, new
                        {
                            Quantity = detail.Quantity,
                            UpdatedAt = DateTime.UtcNow,
                            TicketTypeId = detail.TicketTypeId
                        }, transaction);
                    }

                    // Delete detail records
                    const string deleteDetailsSql = "DELETE FROM RegistrationTicketDetails WHERE RegistrationId = @RegistrationId";
                    await conn.ExecuteAsync(deleteDetailsSql, new { RegistrationId = id }, transaction);
                }

                const string sql = "DELETE FROM EventRegistrations WHERE Id = @Id";
                var rowsAffected = await conn.ExecuteAsync(sql, new { Id = id }, transaction);
                transaction.Commit();
                return rowsAffected > 0;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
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

        public async Task<(bool Success, string Message, int? RegistrationId, int? InvoiceId, string? InvoiceCode)> ProcessCheckoutAsync(
            int userId, 
            CheckoutRequest request,
            int? couponId, 
            decimal totalAmount, 
            decimal discountAmount, 
            decimal finalAmount)
        {
            using var conn = Connection;
            conn.Open();
            using var transaction = conn.BeginTransaction();
            try
            {
                int eventId = request.EventId;
                var selectedTickets = request.Tickets;

                // 1. Kiểm tra tồn kho của từng loại vé và lấy giá bán thực tế của loại vé
                var validatedTickets = new List<(int TicketTypeId, int Quantity, decimal Price)>();
                int totalQuantity = 0;

                foreach (var sel in selectedTickets)
                {
                    const string checkStockSql = "SELECT Id, Name, Price, Quantity, QuantitySold FROM TicketTypes WHERE Id = @TicketTypeId AND EventId = @EventId";
                    var ticketType = await conn.QueryFirstOrDefaultAsync<TicketType>(checkStockSql, new { TicketTypeId = sel.TicketTypeId, EventId = eventId }, transaction);
                    
                    if (ticketType == null)
                    {
                        transaction.Rollback();
                        return (false, $"Loại vé ID {sel.TicketTypeId} không tồn tại hoặc không thuộc sự kiện này.", null, null, null);
                    }

                    int remaining = ticketType.Quantity - ticketType.QuantitySold;
                    if (remaining < sel.Quantity)
                    {
                        transaction.Rollback();
                        return (false, $"Không đủ vé cho loại '{ticketType.Name}' (Còn lại: {remaining}, Yêu cầu: {sel.Quantity}).", null, null, null);
                    }

                    validatedTickets.Add((sel.TicketTypeId, sel.Quantity, ticketType.Price));
                    totalQuantity += sel.Quantity;
                }

                // 2. Kiểm tra xem người dùng đã đăng ký sự kiện này chưa
                const string checkRegSql = "SELECT Id FROM EventRegistrations WHERE UserId = @UserId AND EventId = @EventId";
                var existingRegId = await conn.ExecuteScalarAsync<int?>(checkRegSql, new { UserId = userId, EventId = eventId }, transaction);
                if (existingRegId != null && existingRegId > 0)
                {
                    transaction.Rollback();
                    return (false, "Bạn đã đăng ký tham gia sự kiện này rồi.", null, null, null);
                }

                // 3. Tạo đăng ký EventRegistration chung
                const string insertRegSql = @"
                    INSERT INTO EventRegistrations (EventId, UserId, RegistrationDate, Quantity, Status, FirstName, LastName, PhoneNumber, ContactEmail, IdentityCard, Nationality, Country, City, Gender, BirthDate)
                    VALUES (@EventId, @UserId, @RegistrationDate, @Quantity, 'Registered', @FirstName, @LastName, @PhoneNumber, @ContactEmail, @IdentityCard, @Nationality, @Country, @City, @Gender, @BirthDate);
                    SELECT CAST(SCOPE_IDENTITY() as int);";

                var registrationId = await conn.ExecuteScalarAsync<int>(insertRegSql, new
                {
                    EventId = request.EventId,
                    UserId = userId,
                    RegistrationDate = DateTime.UtcNow,
                    Quantity = totalQuantity,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    PhoneNumber = request.PhoneNumber,
                    ContactEmail = request.ContactEmail,
                    IdentityCard = request.IdentityCard,
                    Nationality = request.Nationality,
                    Country = request.Country,
                    City = request.City,
                    Gender = request.Gender,
                    BirthDate = request.BirthDate
                }, transaction);

                if (registrationId <= 0)
                {
                    transaction.Rollback();
                    return (false, "Không thể tạo bản ghi đăng ký sự kiện.", null, null, null);
                }

                // 4. Lưu chi tiết vé (RegistrationTicketDetails) và trừ kho (cập nhật TicketTypes.QuantitySold)
                foreach (var vt in validatedTickets)
                {
                    const string insertDetailSql = @"
                        INSERT INTO RegistrationTicketDetails (RegistrationId, TicketTypeId, Quantity, Price)
                        VALUES (@RegistrationId, @TicketTypeId, @Quantity, @Price);";

                    await conn.ExecuteAsync(insertDetailSql, new
                    {
                        RegistrationId = registrationId,
                        TicketTypeId = vt.TicketTypeId,
                        Quantity = vt.Quantity,
                        Price = vt.Price
                    }, transaction);

                    const string updateSoldSql = @"
                        UPDATE TicketTypes
                        SET QuantitySold = QuantitySold + @Quantity,
                            UpdatedAt = @UpdatedAt
                        WHERE Id = @TicketTypeId;";

                    await conn.ExecuteAsync(updateSoldSql, new
                    {
                        Quantity = vt.Quantity,
                        UpdatedAt = DateTime.UtcNow,
                        TicketTypeId = vt.TicketTypeId
                    }, transaction);
                }

                // 5. Tạo hóa đơn (Invoices) ở trạng thái Pending hoặc Success
                string invoiceCode = "STK-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + registrationId;
                string paymentMethod = finalAmount > 0 ? "VietQR" : "Miễn phí";
                string paymentStatus = finalAmount > 0 ? "Pending" : "Success";

                const string insertInvoiceSql = @"
                    INSERT INTO Invoices (InvoiceCode, UserId, EventId, Amount, PaymentMethod, PaymentStatus, IssuedDate, CouponId, DiscountAmount)
                    VALUES (@InvoiceCode, @UserId, @EventId, @Amount, @PaymentMethod, @PaymentStatus, @IssuedDate, @CouponId, @DiscountAmount);
                    SELECT CAST(SCOPE_IDENTITY() as int);";

                var invoiceId = await conn.ExecuteScalarAsync<int>(insertInvoiceSql, new
                {
                    InvoiceCode = invoiceCode,
                    UserId = userId,
                    EventId = eventId,
                    Amount = finalAmount,
                    PaymentMethod = paymentMethod,
                    PaymentStatus = paymentStatus,
                    IssuedDate = DateTime.UtcNow,
                    CouponId = couponId,
                    DiscountAmount = discountAmount
                }, transaction);

                // Update RegisteredCount in Events
                const string updateEventCountSql = @"
                    UPDATE Events
                    SET RegisteredCount = RegisteredCount + @Quantity
                    WHERE Id = @EventId";
                await conn.ExecuteAsync(updateEventCountSql, new { EventId = eventId, Quantity = totalQuantity }, transaction);
 
                transaction.Commit();
                return (true, "Đơn hàng của bạn đã được đặt thành công.", registrationId, invoiceId, invoiceCode);
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return (false, $"Lỗi hệ thống trong quá trình thanh toán: {ex.Message}", null, null, null);
            }
        }

        public async Task<string?> GetInvoiceStatusAsync(int invoiceId)
        {
            using var conn = Connection;
            const string sql = "SELECT PaymentStatus FROM Invoices WHERE Id = @Id";
            return await conn.QueryFirstOrDefaultAsync<string>(sql, new { Id = invoiceId });
        }

        public async Task<bool> UpdateRegistrationInfoAsync(int registrationId, int userId, UpdateRegistrationInfoDto dto)
        {
            using var conn = Connection;
            var sql = @"
                UPDATE EventRegistrations
                SET PhoneNumber = @PhoneNumber,
                    IdentityCard = @IdentityCard,
                    Nationality = @Nationality,
                    Country = @Country,
                    City = @City,
                    Gender = @Gender,
                    BirthDate = @BirthDate
                WHERE Id = @RegistrationId AND UserId = @UserId";

            var affectedRows = await conn.ExecuteAsync(sql, new
            {
                RegistrationId = registrationId,
                UserId = userId,
                PhoneNumber = dto.PhoneNumber,
                IdentityCard = dto.IdentityCard,
                Nationality = dto.Nationality,
                Country = dto.Country,
                City = dto.City,
                Gender = dto.Gender,
                BirthDate = dto.BirthDate
            });

            return affectedRows > 0;
        }
    }
}
