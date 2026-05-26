using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs.Users
{
    public class AdminUpdateUserDto
    {
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Tên người dùng phải từ 3 đến 100 ký tự.")]
        public string? UserName { get; set; }

        [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
        public string? Email { get; set; }

        [RegularExpression("^(user|Organizer)$", ErrorMessage = "Vai trò phải là 'user' hoặc 'Organizer'.")]
        public string? Role { get; set; }
    }
}
