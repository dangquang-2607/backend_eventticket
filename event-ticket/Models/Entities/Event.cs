using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace event_ticket.Models.Entities
{
    public class Event
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tiêu đề sự kiện là bắt buộc.")]
        [StringLength(200, ErrorMessage = "Tiêu đề không được vượt quá 200 ký tự.")]
        public string Title { get; set; } = default!;

        [StringLength(4000, ErrorMessage = "Mô tả không được vượt quá 4000 ký tự.")]
        public string Description { get; set; } = default!;

        [StringLength(255, ErrorMessage = "Địa điểm không được vượt quá 255 ký tự.")]
        public string Location { get; set; } = default!;

        [Required(ErrorMessage = "Thời gian bắt đầu là bắt buộc.")]
        public DateTime StartTime { get; set; }

        [Required(ErrorMessage = "Thời gian kết thúc là bắt buộc.")]
        public DateTime EndTime { get; set; }

        [Required(ErrorMessage = "Người tạo là bắt buộc.")]
        public int CreatedBy { get; set; }

        [ForeignKey("CreatedBy")]
        public UserAccount? Creator { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Draft";

        public int MaxAttendees { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TicketPrice { get; set; } = 0;

        public int RegisteredCount { get; set; } = 0;

        public bool IsRegistrationOpen { get; set; } = true;

        [StringLength(500)]
        public string? ImageUrl { get; set; }

        [NotMapped]
        public bool CanUserRegister => IsRegistrationOpen 
                                       && (MaxAttendees == 0 || RegisteredCount < MaxAttendees) 
                                       && (DateTime.UtcNow < StartTime.AddDays(-1));
    }
}
