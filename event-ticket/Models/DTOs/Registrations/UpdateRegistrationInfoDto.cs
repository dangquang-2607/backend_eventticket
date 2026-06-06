using System;
using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs.Registrations
{
    public class UpdateRegistrationInfoDto
    {
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
        [StringLength(20, ErrorMessage = "Số điện thoại không được vượt quá 20 ký tự.")]
        public string? PhoneNumber { get; set; }

        [StringLength(50, ErrorMessage = "CCCD/Hộ chiếu không được vượt quá 50 ký tự.")]
        public string? IdentityCard { get; set; }

        [StringLength(100, ErrorMessage = "Quốc tịch không được vượt quá 100 ký tự.")]
        public string? Nationality { get; set; }

        [StringLength(100, ErrorMessage = "Quốc gia không được vượt quá 100 ký tự.")]
        public string? Country { get; set; }

        [StringLength(100, ErrorMessage = "Thành phố không được vượt quá 100 ký tự.")]
        public string? City { get; set; }

        [StringLength(20, ErrorMessage = "Giới tính không được vượt quá 20 ký tự.")]
        public string? Gender { get; set; }

        public DateTime? BirthDate { get; set; }
    }
}
