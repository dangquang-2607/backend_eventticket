using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs.Events
{
    public class CreateEventDto
    {
        [Required(ErrorMessage = "Tiêu đề sự kiện là bắt buộc.")]
        public string Title { get; set; } = default!;

        [Required(ErrorMessage = "Mô tả sự kiện là bắt buộc.")]
        public string Description { get; set; } = default!;

        [Required(ErrorMessage = "Địa điểm là bắt buộc.")]
        public string Location { get; set; } = default!;

        [Required(ErrorMessage = "Thời gian bắt đầu là bắt buộc.")]
        public DateTime StartTime { get; set; }

        [Required(ErrorMessage = "Thời gian kết thúc là bắt buộc.")]
        public DateTime EndTime { get; set; }

        public string Status { get; set; } = "Draft";

        public int MaxAttendees { get; set; } = 0;

        public decimal TicketPrice { get; set; } = 0;

        public bool IsRegistrationOpen { get; set; } = true;

        public string? ImageUrl { get; set; }
    }
}
