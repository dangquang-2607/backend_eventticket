using event_ticket.Models.DTOs.Events;
using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.IO;

namespace event_ticket.Controllers.Events
{
    [ApiController]
    [Route("api/events")]
    [Authorize]
    public class EventController : Controller
    {
        private readonly IEventRepository _eventRepository;
        private readonly ITicketTypeRepository _ticketTypeRepository;

        public EventController(IEventRepository eventRepository, ITicketTypeRepository ticketTypeRepository)
        {
            _eventRepository = eventRepository;
            _ticketTypeRepository = ticketTypeRepository;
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
                CreatedAt = DateTime.UtcNow,
                Status = createEventDto.Status,
                MaxAttendees = createEventDto.MaxAttendees,
                TicketPrice = createEventDto.TicketPrice,
                IsRegistrationOpen = createEventDto.IsRegistrationOpen,
                ImageUrl = createEventDto.ImageUrl
            };

            var newId = await _eventRepository.CreateAsync(@event);

            // Tự động sinh ra 2 loại vé theo logic:
            // Vé thường: Số lượng 70%, Giá = TicketPrice nhập trên UI
            // Vé VIP: Số lượng 30%, Giá = TicketPrice * 10
            var normalQuantity = (int)Math.Ceiling(@event.MaxAttendees * 0.7);
            var vipQuantity = @event.MaxAttendees - normalQuantity;

            if (normalQuantity > 0)
            {
                await _ticketTypeRepository.CreateTicketTypeAsync(new TicketType
                {
                    Name = "Vé thường",
                    Description = "Vé tham gia hạng thường",
                    Price = @event.TicketPrice,
                    Quantity = normalQuantity,
                    QuantitySold = 0,
                    EventId = newId,
                    StartSaleDate = DateTime.UtcNow,
                    EndSaleDate = @event.StartTime,
                    IsActive = true
                });
            }

            if (vipQuantity > 0)
            {
                await _ticketTypeRepository.CreateTicketTypeAsync(new TicketType
                {
                    Name = "Vé VIP",
                    Description = "Vé tham gia hạng VIP với nhiều ưu đãi",
                    Price = @event.TicketPrice * 10m,
                    Quantity = vipQuantity,
                    QuantitySold = 0,
                    EventId = newId,
                    StartSaleDate = DateTime.UtcNow,
                    EndSaleDate = @event.StartTime,
                    IsActive = true
                });
            }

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

            // Check nếu cả StartTime và EndTime được update
            if (updateEventDto.EndTime.HasValue && updateEventDto.StartTime.HasValue && 
                updateEventDto.EndTime <= updateEventDto.StartTime)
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

            // Cập nhật các trường được cung cấp
            if (!string.IsNullOrEmpty(updateEventDto.Title))
                existingEvent.Title = updateEventDto.Title;

            if (!string.IsNullOrEmpty(updateEventDto.Description))
                existingEvent.Description = updateEventDto.Description;

            if (!string.IsNullOrEmpty(updateEventDto.Location))
                existingEvent.Location = updateEventDto.Location;

            if (updateEventDto.StartTime.HasValue)
                existingEvent.StartTime = updateEventDto.StartTime.Value;

            if (updateEventDto.EndTime.HasValue)
                existingEvent.EndTime = updateEventDto.EndTime.Value;

            if (!string.IsNullOrEmpty(updateEventDto.Status))
                existingEvent.Status = updateEventDto.Status;

            if (updateEventDto.MaxAttendees.HasValue)
            {
                int oldMaxAttendees = existingEvent.MaxAttendees;
                int newMaxAttendees = updateEventDto.MaxAttendees.Value;

                if (oldMaxAttendees != newMaxAttendees)
                {
                    int difference = newMaxAttendees - oldMaxAttendees;

                    // Tự động cộng/trừ số lượng chênh lệch vào Vé thường
                    var allTickets = await _ticketTypeRepository.GetTicketTypesByEventIdAsync(id);
                    var targetTicket = allTickets.FirstOrDefault(t => t.Name == "Vé thường") 
                                    ?? allTickets.OrderByDescending(t => t.Quantity).FirstOrDefault();

                    if (targetTicket != null)
                    {
                        var newTargetQuantity = targetTicket.Quantity + difference;
                        if (newTargetQuantity < 0)
                        {
                            return BadRequest($"Không thể giảm số lượng tối đa xuống {newMaxAttendees} vì loại vé '{targetTicket.Name}' sẽ bị âm số lượng ({newTargetQuantity}).");
                        }
                        
                        targetTicket.Quantity = newTargetQuantity;
                        targetTicket.UpdatedAt = DateTime.UtcNow;
                        await _ticketTypeRepository.UpdateTicketTypeAsync(targetTicket);
                    }
                }

                existingEvent.MaxAttendees = newMaxAttendees;
            }

            if (updateEventDto.TicketPrice.HasValue)
                existingEvent.TicketPrice = updateEventDto.TicketPrice.Value;

            if (updateEventDto.IsRegistrationOpen.HasValue)
                existingEvent.IsRegistrationOpen = updateEventDto.IsRegistrationOpen.Value;

            if (updateEventDto.ImageUrl != null)
                existingEvent.ImageUrl = updateEventDto.ImageUrl;

            existingEvent.UpdatedAt = DateTime.UtcNow;

            var success = await _eventRepository.UpdateAsync(existingEvent);

            return success ? NoContent() : StatusCode(StatusCodes.Status500InternalServerError, "Đã xảy ra lỗi khi cập nhật sự kiện.");
        }

        [Authorize(Roles = "Organizer")]
        [HttpPost("upload-image")]
        public async Task<IActionResult> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Không có file được chọn.");

            // Validate file type
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
            var extension = Path.GetExtension(file.FileName).ToLower();

            if (!allowedTypes.Contains(file.ContentType.ToLower()) && !allowedExtensions.Contains(extension))
                return BadRequest("Chỉ hỗ trợ định dạng JPG, PNG, WebP, GIF.");

            // Max 10MB
            if (file.Length > 10 * 1024 * 1024)
                return BadRequest("File ảnh không được vượt quá 10MB.");

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "events");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var relativeUrl = $"/uploads/events/{fileName}";
            return Ok(new { url = relativeUrl });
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
