using event_ticket.Models.Entities;
using event_ticket.Models.DTOs;
using event_ticket.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using event_management.Models.DTOs;

namespace event_ticket.Controllers
{
    [ApiController]
    [Route("api/events/{eventId}/members")]
    [Authorize]
    public class EventMemberController : ControllerBase
    {
        private readonly IRegistrationRepository _registrationRepository;
        private readonly IEventRepository _eventRepository;

        public EventMemberController(IRegistrationRepository registrationRepository, IEventRepository eventRepository)
        {
            _registrationRepository = registrationRepository;
            _eventRepository = eventRepository;
        }

        [HttpGet]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> GetEventMembers(int eventId)
        {
            var existingEvent = await _eventRepository.GetByIdAsync(eventId);
            if (existingEvent == null)
                return NotFound($"Không tìm thấy sự kiện với ID: {eventId}.");

            var registrations = await _registrationRepository.GetRegistrationsByEventIdAsync(eventId);
            var members = registrations.Select(r => new
            {
                r.UserId,
                r.UserAccount?.Email,
                r.RegistrationDate
            });

            return Ok(members);
        }

        [HttpPost]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> AddMember(int eventId, [FromBody] AddEventMemberDto addMemberDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int currentUserId))
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");

            var existingEvent = await _eventRepository.GetByIdAsync(eventId);
            if (existingEvent == null)
                return NotFound($"Không tìm thấy sự kiện với ID: {eventId}.");

            if (existingEvent.CreatedBy != currentUserId)
                return Forbid("Bạn không có quyền thêm thành viên cho sự kiện này.");

            if (await _registrationRepository.IsUserRegisteredForEventAsync(addMemberDto.UserId, eventId))
                return BadRequest(new { Message = "Thành viên đã đăng ký sự kiện này." });

            var registration = new EventRegistration
            {
                EventId = eventId,
                UserId = addMemberDto.UserId,
                RegistrationDate = DateTime.UtcNow
            };

            await _registrationRepository.AddRegistrationAsync(registration);
            return Ok(new { Message = "Thành viên đã được thêm vào sự kiện." });
        }

        [HttpDelete("{memberId}")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> RemoveMember(int eventId, int memberId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int currentUserId))
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");

            var existingEvent = await _eventRepository.GetByIdAsync(eventId);
            if (existingEvent == null)
                return NotFound($"Không tìm thấy sự kiện với ID: {eventId}.");

            if (existingEvent.CreatedBy != currentUserId)
                return Forbid("Bạn không có quyền xóa thành viên khỏi sự kiện này.");

            var success = await _registrationRepository.DeleteRegistrationAsync(memberId);
            if (success)
                return NoContent();
            else
                return NotFound("Không thể xóa thành viên. Thành viên có thể chưa đăng ký sự kiện này.");
        }
    }
}
