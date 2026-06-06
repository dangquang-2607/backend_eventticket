using event_ticket.Models.DTOs.Tickets;
using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace event_ticket.Controllers.Events
{
    [ApiController]
    [Route("api")]
    [Authorize]
    public class TicketTypeController : ControllerBase
    {
        private readonly ITicketTypeRepository _ticketTypeRepository;
        private readonly IEventRepository _eventRepository;

        public TicketTypeController(ITicketTypeRepository ticketTypeRepository, IEventRepository eventRepository)
        {
            _ticketTypeRepository = ticketTypeRepository;
            _eventRepository = eventRepository;
        }

        /// <summary>
        /// Lấy danh sách loại vé của sự kiện
        /// </summary>
        [HttpGet("events/{eventId}/ticket-types")]
        [AllowAnonymous]
        public async Task<ActionResult<List<TicketTypeDto>>> GetTicketTypesByEventId(int eventId)
        {
            var ticketTypes = await _ticketTypeRepository.GetTicketTypesByEventIdAsync(eventId);
            var ticketTypeDtos = ticketTypes.Select(tt => new TicketTypeDto
            {
                Id = tt.Id,
                Name = tt.Name,
                Description = tt.Description,
                Price = tt.Price,
                Quantity = tt.Quantity,
                QuantitySold = tt.QuantitySold,
                EventId = tt.EventId,
                CreatedAt = tt.CreatedAt,
                UpdatedAt = tt.UpdatedAt,
                StartSaleDate = tt.StartSaleDate,
                EndSaleDate = tt.EndSaleDate,
                IsActive = tt.IsActive
            }).ToList();

            return Ok(ticketTypeDtos);
        }

        /// <summary>
        /// Tạo loại vé mới cho sự kiện
        /// </summary>
        [HttpPost("events/{eventId}/ticket-types")]
        [Authorize(Roles = "Organizer")]
        public async Task<ActionResult<TicketTypeDto>> CreateTicketType(int eventId, [FromBody] CreateTicketTypeDto createDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var eventExists = await _eventRepository.GetByIdAsync(eventId);
            if (eventExists == null)
            {
                return NotFound("Sự kiện không tồn tại.");
            }

            // Tự động cân bằng số lượng vé (Trừ số lượng của vé thường)
            if (createDto.Quantity > 0)
            {
                var allTickets = await _ticketTypeRepository.GetTicketTypesByEventIdAsync(eventId);
                var targetTicket = allTickets.FirstOrDefault(t => t.Name == "Vé thường") 
                                ?? allTickets.OrderByDescending(t => t.Quantity).FirstOrDefault();

                if (targetTicket != null)
                {
                    if (targetTicket.Quantity < createDto.Quantity)
                    {
                        return BadRequest($"Không thể tạo loại vé mới vì loại vé '{targetTicket.Name}' chỉ còn {targetTicket.Quantity} vé, không đủ để bù trừ {createDto.Quantity} vé.");
                    }
                    
                    targetTicket.Quantity -= createDto.Quantity;
                    targetTicket.UpdatedAt = DateTime.UtcNow;
                    await _ticketTypeRepository.UpdateTicketTypeAsync(targetTicket);
                }
            }

            var ticketType = new TicketType
            {
                Name = createDto.Name,
                Description = createDto.Description,
                Price = createDto.Price,
                Quantity = createDto.Quantity,
                QuantitySold = 0,
                EventId = eventId,
                CreatedAt = DateTime.UtcNow,
                StartSaleDate = createDto.StartSaleDate,
                EndSaleDate = createDto.EndSaleDate,
                IsActive = createDto.IsActive
            };

            var id = await _ticketTypeRepository.CreateTicketTypeAsync(ticketType);
            ticketType.Id = id;

            var ticketTypeDto = new TicketTypeDto
            {
                Id = ticketType.Id,
                Name = ticketType.Name,
                Description = ticketType.Description,
                Price = ticketType.Price,
                Quantity = ticketType.Quantity,
                QuantitySold = ticketType.QuantitySold,
                EventId = ticketType.EventId,
                CreatedAt = ticketType.CreatedAt,
                UpdatedAt = ticketType.UpdatedAt,
                StartSaleDate = ticketType.StartSaleDate,
                EndSaleDate = ticketType.EndSaleDate,
                IsActive = ticketType.IsActive
            };

            return CreatedAtAction(nameof(GetTicketTypeById), new { id }, ticketTypeDto);
        }

        /// <summary>
        /// Lấy thông tin chi tiết loại vé
        /// </summary>
        [HttpGet("ticket-types/{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<TicketTypeDto>> GetTicketTypeById(int id)
        {
            var ticketType = await _ticketTypeRepository.GetTicketTypeByIdAsync(id);
            if (ticketType == null)
            {
                return NotFound("Loại vé không tồn tại.");
            }

            var ticketTypeDto = new TicketTypeDto
            {
                Id = ticketType.Id,
                Name = ticketType.Name,
                Description = ticketType.Description,
                Price = ticketType.Price,
                Quantity = ticketType.Quantity,
                QuantitySold = ticketType.QuantitySold,
                EventId = ticketType.EventId,
                CreatedAt = ticketType.CreatedAt,
                UpdatedAt = ticketType.UpdatedAt,
                StartSaleDate = ticketType.StartSaleDate,
                EndSaleDate = ticketType.EndSaleDate,
                IsActive = ticketType.IsActive
            };

            return Ok(ticketTypeDto);
        }

        /// <summary>
        /// Cập nhật thông tin loại vé
        /// </summary>
        [HttpPut("ticket-types/{id}")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> UpdateTicketType(int id, [FromBody] UpdateTicketTypeDto updateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var ticketType = await _ticketTypeRepository.GetTicketTypeByIdAsync(id);
            if (ticketType == null)
            {
                return NotFound("Loại vé không tồn tại.");
            }

            // Cập nhật các trường được cung cấp
            if (!string.IsNullOrEmpty(updateDto.Name))
                ticketType.Name = updateDto.Name;

            if (updateDto.Description != null)
                ticketType.Description = updateDto.Description;

            if (updateDto.Price.HasValue && updateDto.Price > 0)
                ticketType.Price = updateDto.Price.Value;

            if (updateDto.Quantity.HasValue && updateDto.Quantity > 0)
            {
                int oldQuantity = ticketType.Quantity;
                ticketType.Quantity = updateDto.Quantity.Value;

                if (oldQuantity != updateDto.Quantity.Value)
                {
                    int quantityDifference = updateDto.Quantity.Value - oldQuantity;

                    var allTickets = await _ticketTypeRepository.GetTicketTypesByEventIdAsync(ticketType.EventId);
                    var otherTicket = allTickets.FirstOrDefault(t => t.Id != ticketType.Id);
                    
                    if (otherTicket != null)
                    {
                        var newOtherQuantity = otherTicket.Quantity - quantityDifference;
                        if (newOtherQuantity < 0)
                        {
                            return BadRequest($"Không thể cập nhật vì sẽ làm số lượng loại vé '{otherTicket.Name}' bị âm.");
                        }

                        otherTicket.Quantity = newOtherQuantity;
                        otherTicket.UpdatedAt = DateTime.UtcNow;
                        await _ticketTypeRepository.UpdateTicketTypeAsync(otherTicket);
                    }
                }
            }

            if (updateDto.StartSaleDate.HasValue)
                ticketType.StartSaleDate = updateDto.StartSaleDate.Value;

            if (updateDto.EndSaleDate.HasValue)
                ticketType.EndSaleDate = updateDto.EndSaleDate.Value;

            if (updateDto.IsActive.HasValue)
                ticketType.IsActive = updateDto.IsActive.Value;

            ticketType.UpdatedAt = DateTime.UtcNow;

            var result = await _ticketTypeRepository.UpdateTicketTypeAsync(ticketType);
            if (result)
            {
                var ticketTypeDto = new TicketTypeDto
                {
                    Id = ticketType.Id,
                    Name = ticketType.Name,
                    Description = ticketType.Description,
                    Price = ticketType.Price,
                    Quantity = ticketType.Quantity,
                    QuantitySold = ticketType.QuantitySold,
                    EventId = ticketType.EventId,
                    CreatedAt = ticketType.CreatedAt,
                    UpdatedAt = ticketType.UpdatedAt,
                    StartSaleDate = ticketType.StartSaleDate,
                    EndSaleDate = ticketType.EndSaleDate,
                    IsActive = ticketType.IsActive
                };
                return Ok(ticketTypeDto);
            }

            return BadRequest("Không thể cập nhật loại vé.");
        }

        /// <summary>
        /// Xóa loại vé
        /// </summary>
        [HttpDelete("ticket-types/{id}")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> DeleteTicketType(int id)
        {
            var ticketType = await _ticketTypeRepository.GetTicketTypeByIdAsync(id);
            if (ticketType == null)
            {
                return NotFound("Loại vé không tồn tại.");
            }

            // Kiểm tra xem có vé nào đã bán chưa
            if (ticketType.QuantitySold > 0)
            {
                return BadRequest("Không thể xóa loại vé đã có người mua.");
            }

            var result = await _ticketTypeRepository.DeleteTicketTypeAsync(id);
            if (result)
            {
                // Tự động hoàn trả số lượng vé đã xóa về "Vé thường"
                var allTickets = await _ticketTypeRepository.GetTicketTypesByEventIdAsync(ticketType.EventId);
                var targetTicket = allTickets.FirstOrDefault(t => t.Name == "Vé thường") 
                                ?? allTickets.OrderByDescending(t => t.Quantity).FirstOrDefault();

                if (targetTicket != null)
                {
                    targetTicket.Quantity += ticketType.Quantity;
                    targetTicket.UpdatedAt = DateTime.UtcNow;
                    await _ticketTypeRepository.UpdateTicketTypeAsync(targetTicket);
                }

                return Ok(new { Message = "Loại vé đã được xóa thành công." });
            }

            return BadRequest("Không thể xóa loại vé.");
        }
    }
}
