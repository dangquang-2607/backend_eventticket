using System;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using event_ticket.Models.DTOs.Registrations;
using event_ticket.Repositories.Interfaces;
using event_ticket.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace event_ticket.Controllers.Registrations
{
    [ApiController]
    [Route("api/payments")]
    [AllowAnonymous] // Giả lập webhook ngân hàng có thể gọi không cần đăng nhập token (như cơ chế IPN thực tế)
    public class PaymentSimulationController : ControllerBase
    {
        private readonly string _connectionString;
        private readonly IEventRepository _eventRepository;
        private readonly IUserRepository _userRepository;
        private readonly IEmailService _emailService;

        public PaymentSimulationController(
            IConfiguration configuration,
            IEventRepository eventRepository,
            IUserRepository userRepository,
            IEmailService emailService)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                ?? throw new ArgumentNullException("DefaultConnection string is not configured.");
            _eventRepository = eventRepository;
            _userRepository = userRepository;
            _emailService = emailService;
        }

        private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

        [HttpPost("mock-webhook")]
        public async Task<IActionResult> MockPaymentWebhook([FromBody] MockWebhookRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.InvoiceCode))
            {
                return BadRequest(new { Message = "Mã hóa đơn không hợp lệ." });
            }

            using var connection = CreateConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();

            try
            {
                // 1. Tìm kiếm hóa đơn
                const string selectInvoiceSql = @"
                    SELECT Id, InvoiceCode, UserId, EventId, Amount, PaymentStatus 
                    FROM Invoices 
                    WHERE InvoiceCode = @InvoiceCode";
                
                var invoice = await connection.QueryFirstOrDefaultAsync<dynamic>(
                    selectInvoiceSql, 
                    new { InvoiceCode = request.InvoiceCode.Trim() }, 
                    transaction);

                if (invoice == null)
                {
                    transaction.Rollback();
                    return NotFound(new { Message = "Không tìm thấy hóa đơn cần thanh toán." });
                }

                if (invoice.PaymentStatus == "Success")
                {
                    transaction.Rollback();
                    return Ok(new { Message = "Hóa đơn này đã được thanh toán từ trước.", AlreadyPaid = true });
                }

                // 2. Cập nhật trạng thái hóa đơn sang Success
                const string updateInvoiceSql = @"
                    UPDATE Invoices 
                    SET PaymentStatus = 'Success' 
                    WHERE Id = @InvoiceId";
                
                await connection.ExecuteAsync(updateInvoiceSql, new { InvoiceId = invoice.Id }, transaction);

                // 3. Cập nhật trạng thái đăng ký vé sang Confirmed nếu muốn
                const string updateRegSql = @"
                    UPDATE EventRegistrations 
                    SET Status = 'Confirmed' 
                    WHERE EventId = @EventId AND UserId = @UserId";
                
                await connection.ExecuteAsync(updateRegSql, new { EventId = invoice.EventId, UserId = invoice.UserId }, transaction);

                transaction.Commit();

                // 4. Gửi email xác nhận kèm vé QR
                var eventDetails = await _eventRepository.GetByIdAsync((int)invoice.EventId);
                var userAccount = await _userRepository.GetUserByIdAsync((int)invoice.UserId);
                
                if (eventDetails != null && userAccount != null)
                {
                    var qrCodeContent = new QrCodeContentDto
                    {
                        EventName = eventDetails!.Title,
                        AttendeeName = userAccount!.UserName,
                        AttendeeEmail = userAccount!.Email
                    };

                    await _emailService.SendEventRegistrationEmailAsync(userAccount.Email ?? "", eventDetails, qrCodeContent);
                }

                return Ok(new { Message = "Thanh toán giả lập thành công, hóa đơn đã được cập nhật và email vé đã được gửi.", Success = true });
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return StatusCode(500, new { Message = $"Lỗi xử lý thanh toán giả lập: {ex.Message}" });
            }
        }
    }

    public class MockWebhookRequest
    {
        public string InvoiceCode { get; set; } = default!;
    }
}
