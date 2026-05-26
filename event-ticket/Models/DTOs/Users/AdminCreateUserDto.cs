using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs.Users
{
    public class AdminCreateUserDto
    {
        [Required(ErrorMessage = "Tên người dùng là bắt buộc.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Tên người dùng phải từ 3 đến 100 ký tự.")]
        public string UserName { get; set; } = default!;

        [Required(ErrorMessage = "Email là bắt buộc.")]
        [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
        public string Email { get; set; } = default!;

        [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6 đến 100 ký tự.")]
        public string Password { get; set; } = default!;

        [Required(ErrorMessage = "Vai trò là bắt buộc.")]
        [RegularExpression("^(user|Organizer)$", ErrorMessage = "Vai trò phải là 'user' hoặc 'Organizer'.")]
        public string Role { get; set; } = "user";
    }
}
