using event_ticket.Models.DTOs.Registrations;
using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;
using event_ticket.Services.Interfaces;

namespace event_ticket.Services.Implementations
{
    public class RegistrationService : IRegistrationService
    {
        private readonly IEventRepository _eventRepository;
        private readonly IRegistrationRepository _registrationRepository;
        private readonly IUserRepository _userRepository;
        private readonly IEmailService _emailService;

        public RegistrationService(IEventRepository eventRepository,
                                   IRegistrationRepository registrationRepository,
                                   IUserRepository userRepository,
                                   IEmailService emailService)
        {
            _eventRepository = eventRepository;
            _registrationRepository = registrationRepository;
            _userRepository = userRepository;
            _emailService = emailService;
        }

        public async Task<(bool Success, string Message, int? RegistrationId)> RegisterUserForEventAsync(int userId, string userEmail, int eventId)
        {
            var eventDetails = await _eventRepository.GetByIdAsync(eventId);
            if (eventDetails is null)
            {
                return (false, "Sự kiện không tồn tại.", null);
            }

            if (await _registrationRepository.IsUserRegisteredForEventAsync(userId, eventId))
            {
                return (false, "Bạn đã đăng ký sự kiện này rồi.", null);
            }

            var newRegistration = new EventRegistration
            {
                EventId = eventId,
                UserId = userId,
                RegistrationDate = DateTime.UtcNow
            };

            int registrationId = await _registrationRepository.AddRegistrationAsync(newRegistration);
            if (registrationId <= 0)
            {
                return (false, "Không thể hoàn tất đăng ký sự kiện. Vui lòng thử lại.", null);
            }

            var userAccount = await _userRepository.GetUserByIdAsync(userId);
            string attendeeName = userAccount?.UserName ?? "Người tham dự không xác định";

            var qrCodeContent = new QrCodeContentDto
            {
                EventName = eventDetails.Title,
                AttendeeName = attendeeName,
                AttendeeEmail = userEmail
            };

            bool emailSent = await _emailService.SendEventRegistrationEmailAsync(userEmail, eventDetails, qrCodeContent);

            if (emailSent)
            {
                return (true, "Đăng ký sự kiện thành công và email xác nhận đã được gửi.", registrationId);
            }
            else
            {
                return (true, "Đăng ký sự kiện thành công, nhưng không thể gửi email xác nhận. Vui lòng kiểm tra lại địa chỉ email hoặc liên hệ hỗ trợ.", registrationId);
            }
        }
        public async Task<bool> CancelRegistrationAsync(int registrationId, int userId)
        {
            var registration = await _registrationRepository.GetRegistrationByIdAsync(registrationId);
            if (registration is null)
            {
                return false;
            }

            if (registration.UserId != userId)
            {
                return false;
            }

            return await _registrationRepository.DeleteRegistrationAsync(registrationId);
        }
    }
}
