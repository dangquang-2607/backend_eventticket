using event_ticket.Models.DTOs.Registrations;
using event_ticket.Models.Entities;
using event_ticket.Services.Interfaces;
using event_ticket.Settings;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MimeKit;
using QRCoder;
using System.Text.Json;

namespace event_ticket.Services.Implementations
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;
        private readonly IConfiguration _configuration;
        private readonly ITokenService _tokenService;
        private readonly ILogger<EmailService> _logger;

        public EmailService(
            IOptions<EmailSettings> emailSettings,
            IConfiguration configuration,
            ITokenService tokenService,
            ILogger<EmailService> logger)
        {
            _emailSettings = emailSettings.Value;
            _configuration = configuration;
            _tokenService = tokenService;
            _logger = logger;
        }

        public async Task<bool> SendEventRegistrationEmailAsync(string recipientEmail, Event eventDetails, QrCodeContentDto qrCodeContent)
        {
            try
            {
                // 1. Tạo JWT từ QrCodeContentDto
                string jwtForQr = _tokenService.GenerateEventQrToken(qrCodeContent);

                // 2. Tạo QR code từ JWT
                byte[] qrCodeBytes = GenerateQrCode(jwtForQr);

                if (qrCodeBytes == null || qrCodeBytes.Length == 0)
                    return false;

                // 3. Tạo email
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_emailSettings.SenderName, _emailSettings.SenderEmail));
                message.To.Add(new MailboxAddress("", recipientEmail));
                message.Subject = $"Xác nhận Đăng ký Sự kiện: {eventDetails.Title}";

                var builder = new BodyBuilder();
                var image = builder.LinkedResources.Add("qrcode.png", qrCodeBytes);
                image.ContentId = Guid.NewGuid().ToString();

                builder.HtmlBody = $@"
                <p>Xin chào {qrCodeContent.AttendeeName},</p>
                <p>Cảm ơn bạn đã đăng ký tham gia sự kiện <strong>{eventDetails.Title}</strong>!</p>
                <p>Dưới đây là thông tin chi tiết về sự kiện:</p>
                <ul>
                    <li><strong>Tên sự kiện:</strong> {eventDetails.Title}</li>
                    <li><strong>Mô tả:</strong> {eventDetails.Description}</li>
                    <li><strong>Địa điểm:</strong> {eventDetails.Location}</li>
                    <li><strong>Thời gian bắt đầu:</strong> {eventDetails.StartTime:dd/MM/yyyy HH:mm}</li>
                    <li><strong>Thời gian kết thúc:</strong> {eventDetails.EndTime:dd/MM/yyyy HH:mm}</li>
                </ul>
                <p>Vui lòng sử dụng mã QR dưới đây để điểm danh khi đến sự kiện:</p>
                <img src='cid:{image.ContentId}' alt='Mã QR điểm danh' style='width:200px;height:200px;display:block;margin:10px auto;' />
                <p>Chúng tôi rất mong được gặp bạn!</p>
                <p>Trân trọng,</p>
                <p>{_emailSettings.SenderName}</p>";

                message.Body = builder.ToMessageBody();

                // 4. Gửi email
                using (var client = new SmtpClient())
                {
                    await client.ConnectAsync(_emailSettings.SmtpHost, _emailSettings.SmtpPort, SecureSocketOptions.StartTls);
                    await client.AuthenticateAsync(_emailSettings.SmtpUsername, _emailSettings.SmtpPassword);
                    await client.SendAsync(message);
                    await client.DisconnectAsync(true);
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi email đăng ký sự kiện đến {RecipientEmail}. SmtpHost: {Host}:{Port}, Username: {User}",
                    recipientEmail, _emailSettings.SmtpHost, _emailSettings.SmtpPort, _emailSettings.SmtpUsername);
                return false;
            }
        }
        public Task<bool> SendEmailChangeConfirmation(string currentEmail, string newEmail, string token)
        { 
            var appBaseUrl = _configuration["AppBaseUrl"] ?? throw new InvalidOperationException("AppBaseUrl is not configured.");

            var confirmationLink = $"{appBaseUrl}/api/profile/email/confirm-change?token={token}";
            var subject = "Xác nhận thay đổi địa chỉ email của bạn";
            var bodyHtml = $@"
                    <p>Xin chào,</p>
                    <p>Bạn đã yêu cầu thay đổi địa chỉ email từ <strong>{currentEmail}</strong> sang <strong>{newEmail}</strong>.</p>
                    <p>Vui lòng nhấp vào đường link dưới đây để xác nhận việc thay đổi:</p>
                    <p><a href='{confirmationLink}'>Xác nhận thay đổi Email</a></p>
                    <p>Nếu bạn không thực hiện yêu cầu này, vui lòng bỏ qua email này.</p>";

            return SendEmailAsync(newEmail, subject, bodyHtml, null);
        }
        private async Task<bool> SendEmailAsync(string recipientEmail, string subject, string bodyHtml, byte[]? qrCodeBytes)
        {
            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_emailSettings.SenderName, _emailSettings.SenderEmail));
                message.To.Add(new MailboxAddress("", recipientEmail));
                message.Subject = subject;

                var builder = new BodyBuilder
                {
                    HtmlBody = bodyHtml
                };

                if (qrCodeBytes != null)
                {
                    var image = builder.LinkedResources.Add("qrcode.png", qrCodeBytes);
                    image.ContentId = "qrcode.png";
                }

                message.Body = builder.ToMessageBody();

                using (var client = new SmtpClient())
                {
                    await client.ConnectAsync(_emailSettings.SmtpHost, _emailSettings.SmtpPort, SecureSocketOptions.StartTls);
                    await client.AuthenticateAsync(_emailSettings.SmtpUsername, _emailSettings.SmtpPassword);
                    await client.SendAsync(message);
                    await client.DisconnectAsync(true);
                }
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi email đến {RecipientEmail}. SmtpHost: {Host}:{Port}, Username: {User}",
                    recipientEmail, _emailSettings.SmtpHost, _emailSettings.SmtpPort, _emailSettings.SmtpUsername);
                return false;
            }
        }
        private byte[] GenerateQrCode(string qrCodeData)
        {
            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            {
                QRCodeData qrCodeRawData = qrGenerator.CreateQrCode(qrCodeData, QRCodeGenerator.ECCLevel.Q);
                using (PngByteQRCode qrCode = new PngByteQRCode(qrCodeRawData))
                {
                    return qrCode.GetGraphic(20);
                }
            }
        }
    }
}
