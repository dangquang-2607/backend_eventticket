using event_ticket.Models.DTOs;
using event_ticket.Models.Entities;
using event_ticket.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace event_ticket.Controllers
{
    [ApiController]
    [Route("api/events")]
    [Authorize]
    public class EventController : Controller
    {
        private readonly IEventRepository _eventRepository;
        public EventController(IEventRepository eventRepository)
        {
            _eventRepository = eventRepository;
        }
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var events = await _eventRepository.GetAllAsync();
            return Ok(events);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var ev = await _eventRepository.GetByIdAsync(id);
            if (ev is null)
                return NotFound();
            return Ok(ev);
        }
        [Authorize(Roles = "Organizer")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateEventDto createEventDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (createEventDto.EndTime <= createEventDto.StartTime)
            {
                ModelState.AddModelError("EndTime", "Thời gian kết thúc phải sau thời gian bắt đầu.");
                return BadRequest(ModelState);
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            var @event = new Event
            {
                Title = createEventDto.Title,
                Description = createEventDto.Description,
                Location = createEventDto.Location,
                StartTime = createEventDto.StartTime,
                EndTime = createEventDto.EndTime,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            var newId = await _eventRepository.CreateAsync(@event);

            return CreatedAtAction(
                nameof(GetById),
                new { id = newId },
                new
                {
                    Id = newId,
                    Title = @event.Title,
                    StartTime = @event.StartTime,
                    EndTime = @event.EndTime,
                    Location = @event.Location
                }
            );
        }
        [Authorize(Roles = "Organizer")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateEventDto updateEventDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (updateEventDto.EndTime <= updateEventDto.StartTime)
            {
                ModelState.AddModelError("EndTime", "Thời gian kết thúc phải sau thời gian bắt đầu.");
                return BadRequest(ModelState);
            }

            var existingEvent = await _eventRepository.GetByIdAsync(id);
            if (existingEvent is null)
            {
                return NotFound($"Không tìm thấy sự kiện với ID: {id}.");
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            if (existingEvent.CreatedBy != userId)
            {
                return Forbid("Bạn không được phép cập nhật sự kiện này vì bạn không phải là người tạo.");
            }

            existingEvent.Title = updateEventDto.Title;
            existingEvent.Description = updateEventDto.Description;
            existingEvent.Location = updateEventDto.Location;
            existingEvent.StartTime = updateEventDto.StartTime;
            existingEvent.EndTime = updateEventDto.EndTime;

            var success = await _eventRepository.UpdateAsync(existingEvent);

            return success ? NoContent() : StatusCode(StatusCodes.Status500InternalServerError, "Đã xảy ra lỗi khi cập nhật sự kiện.");
        }
        [Authorize(Roles = "Organizer")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var existingEvent = await _eventRepository.GetByIdAsync(id);
            if (existingEvent is null)
            {
                return NotFound($"Không tìm thấy sự kiện với ID: {id}.");
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Không tìm thấy hoặc ID người dùng không hợp lệ.");
            }

            if (existingEvent.CreatedBy != userId)
            {
                return Forbid("Bạn không được phép xóa sự kiện này vì bạn không phải là người tạo.");
            }

            var success = await _eventRepository.DeleteAsync(id);
            return success ? NoContent() : StatusCode(StatusCodes.Status500InternalServerError, "Đã xảy ra lỗi khi xóa sự kiện.");
        }


    }
}
