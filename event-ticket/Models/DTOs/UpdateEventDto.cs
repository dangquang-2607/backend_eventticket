using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs
{
    public class UpdateEventDto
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
    }
}
